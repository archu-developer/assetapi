using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class ServiceIntakeService : IServiceIntakeService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;
        private readonly INotificationService _notificationService;

        public ServiceIntakeService(IUnitOfWork unitOfWork, ITenantService tenantService, INotificationService notificationService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _notificationService = notificationService;
        }

        // ── Branch User Operations ──

        public async Task<ServiceIntakeDto> CreateIntakeAsync(int branchId, int userId, CreateServiceIntakeDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");
            var intakeNumber = $"SI-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";

            var intake = new ServiceIntake
            {
                CompanyId = companyId,
                IntakeNumber = intakeNumber,
                BranchId = branchId,
                ReportedById = userId,
                Status = ServiceIntakeStatuses.Draft,
                Priority = dto.Priority,
                Notes = dto.Notes
            };

            await _unitOfWork.Repository<ServiceIntake>().AddAsync(intake);
            await _unitOfWork.CompleteAsync();

            foreach (var itemDto in dto.Items)
            {
                var item = new ServiceIntakeItem
                {
                    CompanyId = companyId,
                    ServiceIntakeId = intake.Id,
                    AssetMasterId = itemDto.AssetMasterId,
                    DamagedAssetUnitId = itemDto.DamagedAssetUnitId,
                    DamagedQuantity = itemDto.DamagedQuantity,
                    ApprovedQuantity = 0,
                    ReplacedQuantity = 0,
                    FailureCategory = itemDto.FailureCategory,
                    DamageDescription = itemDto.DamageDescription,
                    ItemStatus = ServiceIntakeItemStatuses.Pending
                };
                await _unitOfWork.Repository<ServiceIntakeItem>().AddAsync(item);
            }
            await _unitOfWork.CompleteAsync();

            return await GetIntakeByIdAsync(intake.Id) ?? throw new InvalidOperationException("Failed to create intake");
        }

        public async Task<ServiceIntakeDto?> UpdateIntakeAsync(int intakeId, int userId, UpdateServiceIntakeDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;
            if (intake.Status != ServiceIntakeStatuses.Draft)
                throw new InvalidOperationException("Only draft intakes can be edited.");
            if (intake.ReportedById != userId)
                throw new InvalidOperationException("You can only edit your own intakes.");

            if (dto.Priority != null) intake.Priority = dto.Priority;
            if (dto.Notes != null) intake.Notes = dto.Notes;
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);

            if (dto.Items != null)
            {
                var existingItems = await _unitOfWork.Repository<ServiceIntakeItem>()
                    .GetAsync(i => i.ServiceIntakeId == intakeId);
                foreach (var item in existingItems)
                    await _unitOfWork.Repository<ServiceIntakeItem>().DeleteAsync(item);

                var companyId = _tenantService.GetCompanyId() ?? 0;
                foreach (var itemDto in dto.Items)
                {
                    await _unitOfWork.Repository<ServiceIntakeItem>().AddAsync(new ServiceIntakeItem
                    {
                        CompanyId = companyId,
                        ServiceIntakeId = intakeId,
                        AssetMasterId = itemDto.AssetMasterId,
                        DamagedQuantity = itemDto.DamagedQuantity,
                        FailureCategory = itemDto.FailureCategory,
                        DamageDescription = itemDto.DamageDescription,
                        ItemStatus = ServiceIntakeItemStatuses.Pending
                    });
                }
            }

            await _unitOfWork.CompleteAsync();
            return await GetIntakeByIdAsync(intakeId);
        }

        public async Task<bool> SubmitIntakeAsync(int intakeId, int userId)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return false;
            if (intake.Status != ServiceIntakeStatuses.Draft)
                throw new InvalidOperationException("Only draft intakes can be submitted.");
            if (intake.ReportedById != userId)
                throw new InvalidOperationException("You can only submit your own intakes.");

            var items = await _unitOfWork.Repository<ServiceIntakeItem>()
                .GetAsync(i => i.ServiceIntakeId == intakeId);
            if (!items.Any())
                throw new InvalidOperationException("Intake must have at least one item.");

            intake.Status = ServiceIntakeStatuses.Submitted;
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> CancelIntakeAsync(int intakeId, int userId)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return false;
            if (intake.Status != ServiceIntakeStatuses.Draft && intake.Status != ServiceIntakeStatuses.Submitted)
                throw new InvalidOperationException("Only draft or submitted intakes can be cancelled.");
            if (intake.ReportedById != userId)
                throw new InvalidOperationException("You can only cancel your own intakes.");

            intake.Status = ServiceIntakeStatuses.Cancelled;
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<ServiceIntakeDto>> GetMyBranchIntakesAsync(int branchId)
        {
            var intakes = await _unitOfWork.Repository<ServiceIntake>()
                .GetAsync(r => r.BranchId == branchId);
            var result = new List<ServiceIntakeDto>();
            foreach (var r in intakes.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<ServiceIntakeDto?> GetIntakeByIdAsync(int intakeId)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;
            return await MapToDto(intake);
        }

        // ── Admin Operations ──

        public async Task<IEnumerable<ServiceIntakeDto>> GetAllIntakesAsync(string? status = null, int? branchId = null)
        {
            var intakes = await _unitOfWork.Repository<ServiceIntake>().GetAllAsync();
            var filtered = intakes.AsEnumerable();
            if (!string.IsNullOrEmpty(status))
                filtered = filtered.Where(r => r.Status == status);
            if (branchId.HasValue)
                filtered = filtered.Where(r => r.BranchId == branchId.Value);

            var result = new List<ServiceIntakeDto>();
            foreach (var r in filtered.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<ServiceIntakeDto?> ReviewIntakeAsync(int intakeId, int adminUserId, ReviewServiceIntakeDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;

            if (intake.Status != ServiceIntakeStatuses.Submitted && intake.Status != ServiceIntakeStatuses.UnderReview)
                throw new InvalidOperationException("Only submitted intakes can be reviewed.");

            var items = await _unitOfWork.Repository<ServiceIntakeItem>()
                .GetAsync(i => i.ServiceIntakeId == intakeId);

            foreach (var reviewItem in dto.Items)
            {
                var item = items.FirstOrDefault(i => i.Id == reviewItem.ItemId);
                if (item == null) continue;

                item.ApprovedQuantity = reviewItem.ApprovedQuantity;
                item.InspectionNotes = reviewItem.InspectionNotes;
                item.WarrantyCovered = reviewItem.WarrantyCovered;
                item.InsuranceCovered = reviewItem.InsuranceCovered;
                item.AdminRemarks = reviewItem.AdminRemarks;
                item.ServiceType = reviewItem.ServiceType ?? ServiceTypes.Replacement;

                if (dto.Decision == "REJECTED")
                    item.ItemStatus = ServiceIntakeItemStatuses.Rejected;
                else if (reviewItem.ApprovedQuantity > 0)
                    item.ItemStatus = ServiceIntakeItemStatuses.Replace;
                else
                    item.ItemStatus = ServiceIntakeItemStatuses.Rejected;

                await _unitOfWork.Repository<ServiceIntakeItem>().UpdateAsync(item);
            }

            intake.ReviewedById = adminUserId;
            intake.ReviewedAt = DateTime.UtcNow;
            intake.ReviewRemarks = dto.ReviewRemarks;

            intake.Status = dto.Decision switch
            {
                "APPROVED" => ServiceIntakeStatuses.Approved,
                "PARTIALLY_APPROVED" => ServiceIntakeStatuses.PartiallyApproved,
                "REJECTED" => ServiceIntakeStatuses.Rejected,
                _ => intake.Status
            };

            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();

            return await GetIntakeByIdAsync(intakeId);
        }

        public async Task<ServiceIntakeDto?> ReplaceIntakeItemsAsync(int intakeId, int adminUserId, ReplaceServiceIntakeDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) throw new InvalidOperationException("Intake not found.");

            if (intake.Status != ServiceIntakeStatuses.Approved &&
                intake.Status != ServiceIntakeStatuses.PartiallyApproved &&
                intake.Status != ServiceIntakeStatuses.PartiallyReplaced)
                throw new InvalidOperationException("Intake must be approved before replacement.");

            var companyId = _tenantService.GetCompanyId() ?? 0;

            foreach (var replaceItem in dto.Items)
            {
                var item = await _unitOfWork.Repository<ServiceIntakeItem>().GetByIdAsync(replaceItem.ItemId);
                if (item == null) continue;

                var remainingToReplace = item.ApprovedQuantity - item.ReplacedQuantity;
                if (replaceItem.Quantity > remainingToReplace)
                    throw new InvalidOperationException($"Cannot replace more than remaining approved quantity ({remainingToReplace}) for item {item.Id}.");

                // 1. Validate & deduct from admin source branch
                var sourceStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.AssetMasterId == item.AssetMasterId && s.BranchId == dto.SourceBranchId);
                var sourceStock = sourceStocks.FirstOrDefault();
                if (sourceStock == null || sourceStock.AvailableQuantity < replaceItem.Quantity)
                    throw new InvalidOperationException($"Insufficient stock at source branch for asset {item.AssetMasterId}.");

                sourceStock.AvailableQuantity -= replaceItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);

                // TransferOut from source
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = -replaceItem.Quantity,
                    DeltaQuantity = -replaceItem.Quantity,
                    Type = TransactionType.TransferOut,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Replacement sent to Branch {intake.BranchId} (SI: {intake.IntakeNumber}, Item: {item.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // Handle Serialized AssetUnits for Replacement (new units from admin inventory)
                if (replaceItem.AssetUnitIds != null && replaceItem.AssetUnitIds.Any())
                {
                    var units = await _unitOfWork.Repository<AssetUnit>()
                        .GetAsync(u => replaceItem.AssetUnitIds.Contains(u.Id) && u.BranchId == dto.SourceBranchId);

                    foreach (var unit in units)
                    {
                        unit.BranchId = intake.BranchId;
                        unit.Status = "Transferred"; // Transferred to sub-branch as replacement
                        await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                        await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                        {
                            CompanyId = companyId,
                            AssetUnitId = unit.Id,
                            EventType = "Replaced",
                            Description = $"Sent as replacement to Branch {intake.BranchId} (SI: {intake.IntakeNumber})",
                            BranchId = intake.BranchId,
                            PerformedById = adminUserId
                        });

                        // Sync legacy Asset record
                        var legacyAssets = await _unitOfWork.Repository<Asset>()
                            .GetAsync(la => la.SerialNumber == unit.SerialNumber && la.AssetMasterId == unit.AssetMasterId);
                        var legacyAsset = legacyAssets.FirstOrDefault();
                        if (legacyAsset != null)
                        {
                            legacyAsset.CurrentLocationId = intake.BranchId;
                            legacyAsset.CurrentLocationType = AssetLocationType.Branch;
                            legacyAsset.Status = AssetStatus.Transferred;
                            await _unitOfWork.Repository<Asset>().UpdateAsync(legacyAsset);
                        }
                    }
                }

                // Retire the damaged/old asset units — clear insurance & warranty, move back to admin
                var damagedUnitsToRetire = new List<AssetUnit>();

                if (item.DamagedAssetUnitId.HasValue)
                {
                    var damagedUnit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                    if (damagedUnit != null)
                        damagedUnitsToRetire.Add(damagedUnit);
                }
                else
                {
                    // Fallback: find old units at the sub-branch for this asset type (exclude the new replacement units we just sent)
                    var newUnitIds = replaceItem.AssetUnitIds ?? new List<int>();
                    var branchUnits = await _unitOfWork.Repository<AssetUnit>()
                        .GetAsync(u => u.AssetMasterId == item.AssetMasterId
                            && u.BranchId == intake.BranchId
                            && u.Status != "Replaced"
                            && !newUnitIds.Contains(u.Id));
                    // Take only the number we're replacing
                    damagedUnitsToRetire.AddRange(branchUnits.Take(replaceItem.Quantity));
                }

                foreach (var damagedUnit in damagedUnitsToRetire)
                {
                    // Archive current insurance before clearing
                    if (damagedUnit.InsurancePolicyNumber != null || damagedUnit.InsuranceEndDate != null)
                    {
                        await _unitOfWork.Repository<AssetUnitInsuranceHistory>().AddAsync(new AssetUnitInsuranceHistory
                        {
                            CompanyId = companyId,
                            AssetUnitId = damagedUnit.Id,
                            InsuranceProvider = damagedUnit.InsuranceProvider,
                            InsurancePolicyNumber = damagedUnit.InsurancePolicyNumber,
                            InsuranceStartDate = damagedUnit.InsuranceStartDate,
                            InsuranceEndDate = damagedUnit.InsuranceEndDate,
                            Remarks = $"Archived on asset replacement (SI: {intake.IntakeNumber})"
                        });
                    }

                    // Archive current warranty before clearing
                    if (damagedUnit.WarrantyEndDate != null)
                    {
                        await _unitOfWork.Repository<AssetUnitWarrantyHistory>().AddAsync(new AssetUnitWarrantyHistory
                        {
                            CompanyId = companyId,
                            AssetUnitId = damagedUnit.Id,
                            WarrantyProvider = damagedUnit.WarrantyProvider,
                            WarrantyStartDate = damagedUnit.WarrantyStartDate,
                            WarrantyEndDate = damagedUnit.WarrantyEndDate,
                            Remarks = $"Archived on asset replacement (SI: {intake.IntakeNumber})"
                        });
                    }

                    // Move damaged unit back to admin (source branch) and mark as Replaced
                    damagedUnit.Status = "Replaced";
                    damagedUnit.BranchId = dto.SourceBranchId;
                    damagedUnit.InsuranceProvider = null;
                    damagedUnit.InsurancePolicyNumber = null;
                    damagedUnit.InsuranceStartDate = null;
                    damagedUnit.InsuranceEndDate = null;
                    damagedUnit.WarrantyProvider = null;
                    damagedUnit.WarrantyStartDate = null;
                    damagedUnit.WarrantyEndDate = null;
                    await _unitOfWork.Repository<AssetUnit>().UpdateAsync(damagedUnit);

                    await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                    {
                        CompanyId = companyId,
                        AssetUnitId = damagedUnit.Id,
                        EventType = "Retired",
                        Description = $"Damaged asset returned to admin inventory (SI: {intake.IntakeNumber}). Insurance & warranty cleared.",
                        BranchId = dto.SourceBranchId,
                        PerformedById = adminUserId
                    });
                }

                // 2. Sub-branch stock: net change = 0 (old damaged unit removed, new replacement added)
                // No need to change target branch available qty — it's a swap
                // Just record the transfer-in transaction for audit trail
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = intake.BranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = replaceItem.Quantity,
                    DeltaQuantity = 0,
                    Type = TransactionType.Adjustment,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Replacement from Branch {dto.SourceBranchId} (SI: {intake.IntakeNumber}, Item: {item.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // 3. Move damaged items to DefectiveQuantity on the SOURCE (admin) branch
                sourceStock.DefectiveQuantity += replaceItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = replaceItem.Quantity,
                    DeltaQuantity = 0,
                    Type = TransactionType.Adjustment,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Damaged asset received back from Branch {intake.BranchId} (SI: {intake.IntakeNumber}, Item: {item.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // 4. Update item tracking
                item.ReplacedQuantity += replaceItem.Quantity;
                if (item.ReplacedQuantity >= item.ApprovedQuantity)
                    item.ItemStatus = ServiceIntakeItemStatuses.Replaced;
                else
                    item.ItemStatus = ServiceIntakeItemStatuses.PartiallyReplaced;
                await _unitOfWork.Repository<ServiceIntakeItem>().UpdateAsync(item);

                await _unitOfWork.CompleteAsync();
            }

            // Update overall intake status
            var allItems = await _unitOfWork.Repository<ServiceIntakeItem>()
                .GetAsync(i => i.ServiceIntakeId == intakeId);
            var allReplaced = allItems.All(i =>
                i.ItemStatus == ServiceIntakeItemStatuses.Replaced ||
                i.ItemStatus == ServiceIntakeItemStatuses.Rejected);
            var anyReplaced = allItems.Any(i => i.ReplacedQuantity > 0);

            if (allReplaced)
                intake.Status = ServiceIntakeStatuses.Replaced;
            else if (anyReplaced)
                intake.Status = ServiceIntakeStatuses.PartiallyReplaced;

            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();

            return await GetIntakeByIdAsync(intakeId);
        }

        public async Task<IEnumerable<ReplacedAssetDto>> GetReplacedAssetsAsync()
        {
            var items = await _unitOfWork.Repository<ServiceIntakeItem>()
                .GetAsync(i => i.ItemStatus == ServiceIntakeItemStatuses.Replaced);

            var result = new List<ReplacedAssetDto>();
            foreach (var item in items.OrderByDescending(i => i.CreatedAt))
            {
                var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(item.ServiceIntakeId);
                if (intake == null) continue;
                var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(intake.BranchId);
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);

                string? damagedSerial = null;
                if (item.DamagedAssetUnitId.HasValue)
                {
                    var damagedUnit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                    damagedSerial = damagedUnit?.SerialNumber;
                }

                result.Add(new ReplacedAssetDto
                {
                    ServiceIntakeItemId = item.Id,
                    ServiceIntakeId = intake.Id,
                    IntakeNumber = intake.IntakeNumber,
                    BranchName = branch?.Name ?? "",
                    AssetMasterId = item.AssetMasterId,
                    AssetName = asset?.AssetName ?? "",
                    AssetNumber = asset?.AssetNumber ?? "",
                    DamagedAssetUnitId = item.DamagedAssetUnitId,
                    DamagedSerialNumber = damagedSerial,
                    FailureCategory = item.FailureCategory,
                    DamageDescription = item.DamageDescription,
                    InspectionNotes = item.InspectionNotes,
                    WarrantyCovered = item.WarrantyCovered,
                    InsuranceCovered = item.InsuranceCovered,
                    AdminRemarks = item.AdminRemarks,
                    ReplacedAt = intake.ReviewedAt ?? intake.CreatedAt
                });
            }
            return result;
        }

        // ── Mapping ──

        private async Task<ServiceIntakeDto> MapToDto(ServiceIntake intake)
        {
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(intake.BranchId);
            var reportedBy = await _unitOfWork.Repository<User>().GetByIdAsync(intake.ReportedById);

            string? reviewedByName = null;
            if (intake.ReviewedById.HasValue)
            {
                var reviewer = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == intake.ReviewedById.Value, true)).FirstOrDefault();
                reviewedByName = reviewer?.Username;
            }

            var items = await _unitOfWork.Repository<ServiceIntakeItem>()
                .GetAsync(i => i.ServiceIntakeId == intake.Id);

            var itemDtos = new List<ServiceIntakeItemDto>();
            foreach (var item in items)
            {
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
                string? damagedSerial = null;
                if (item.DamagedAssetUnitId.HasValue)
                {
                    var damagedUnit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                    damagedSerial = damagedUnit?.SerialNumber;
                }
                string? technicianName = null;
                if (item.TechnicianId.HasValue)
                {
                    var tech = await _unitOfWork.Repository<Technician>().GetByIdAsync(item.TechnicianId.Value);
                    technicianName = tech?.Name;
                }

                itemDtos.Add(new ServiceIntakeItemDto
                {
                    Id = item.Id,
                    AssetMasterId = item.AssetMasterId,
                    AssetNumber = asset?.AssetNumber ?? "",
                    AssetName = asset?.AssetName ?? "",
                    DamagedAssetUnitId = item.DamagedAssetUnitId,
                    DamagedSerialNumber = damagedSerial,
                    DamagedQuantity = item.DamagedQuantity,
                    ApprovedQuantity = item.ApprovedQuantity,
                    ReplacedQuantity = item.ReplacedQuantity,
                    FailureCategory = item.FailureCategory,
                    DamageDescription = item.DamageDescription,
                    ItemStatus = item.ItemStatus,
                    InspectionNotes = item.InspectionNotes,
                    WarrantyCovered = item.WarrantyCovered,
                    InsuranceCovered = item.InsuranceCovered,
                    AdminRemarks = item.AdminRemarks,
                    ServiceType = item.ServiceType,
                    RepairNotes = item.RepairNotes,
                    SentForRepairDate = item.SentForRepairDate,
                    RepairCompletedDate = item.RepairCompletedDate,
                    ReturnedDate = item.ReturnedDate,
                    TechnicianId = item.TechnicianId,
                    TechnicianName = technicianName,
                    ScheduledVisitDate = item.ScheduledVisitDate,
                    ActualVisitDate = item.ActualVisitDate,
                    TechnicianNotes = item.TechnicianNotes,
                    TransferImages = await GetFirstShareImages(intake.BranchId, item.AssetMasterId)
                });
            }

            return new ServiceIntakeDto
            {
                Id = intake.Id,
                IntakeNumber = intake.IntakeNumber,
                BranchId = intake.BranchId,
                BranchName = branch?.Name ?? "",
                ReportedByName = reportedBy?.Username ?? "",
                ReportedByEmail = reportedBy?.Email ?? "",
                Status = intake.Status,
                Priority = intake.Priority,
                Notes = intake.Notes,
                ReviewRemarks = intake.ReviewRemarks,
                ReviewedByName = reviewedByName,
                ReviewedAt = intake.ReviewedAt,
                CreatedAt = intake.CreatedAt,
                Items = itemDtos
            };
        }

        // ── Repair & Return ──

        public async Task<ServiceIntakeDto?> UpdateRepairStatusAsync(int intakeId, UpdateRepairStatusDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;

            var item = await _unitOfWork.Repository<ServiceIntakeItem>().GetByIdAsync(dto.ItemId);
            if (item == null || item.ServiceIntakeId != intakeId)
                throw new InvalidOperationException("Item not found in this intake.");
            if (item.ServiceType != ServiceTypes.RepairReturn)
                throw new InvalidOperationException("Item is not a Repair & Return type.");

            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            switch (dto.Status)
            {
                case "IN_REPAIR":
                    item.ItemStatus = ServiceIntakeItemStatuses.InRepair;
                    item.SentForRepairDate = DateTime.UtcNow;
                    item.RepairNotes = dto.RepairNotes;
                    if (item.DamagedAssetUnitId.HasValue)
                    {
                        var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                        if (unit != null)
                        {
                            unit.Status = "InRepair";
                            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);
                        }
                    }
                    break;

                case "REPAIRED":
                    item.ItemStatus = ServiceIntakeItemStatuses.Repaired;
                    item.RepairCompletedDate = DateTime.UtcNow;
                    if (dto.RepairNotes != null) item.RepairNotes = dto.RepairNotes;
                    break;

                case "RETURNED":
                    item.ItemStatus = ServiceIntakeItemStatuses.Returned;
                    item.ReturnedDate = DateTime.UtcNow;
                    if (dto.RepairNotes != null) item.RepairNotes = dto.RepairNotes;
                    if (item.DamagedAssetUnitId.HasValue)
                    {
                        var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                        if (unit != null)
                        {
                            unit.Status = "Transferred";
                            unit.BranchId = intake.BranchId;
                            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                            await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                            {
                                CompanyId = companyId,
                                AssetUnitId = unit.Id,
                                EventType = "RepairReturned",
                                Description = $"Repaired and returned to Branch {intake.BranchId} (SI: {intake.IntakeNumber})",
                                BranchId = intake.BranchId
                            });
                        }
                    }
                    break;

                default:
                    throw new InvalidOperationException($"Invalid repair status: {dto.Status}");
            }

            await _unitOfWork.Repository<ServiceIntakeItem>().UpdateAsync(item);
            UpdateIntakeCompletionStatus(intake, await _unitOfWork.Repository<ServiceIntakeItem>().GetAsync(i => i.ServiceIntakeId == intakeId));
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();

            // Notify branch on status changes
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
            var assetName = asset?.AssetName ?? "asset";
            if (dto.Status == "RETURNED")
            {
                await _notificationService.CreateNotificationAsync(
                    $"Asset Repaired & Returned — {intake.IntakeNumber}",
                    $"{assetName} has been repaired and returned to your branch.",
                    "ServiceIntake", "BRANCH",
                    targetBranchId: intake.BranchId,
                    referenceId: intake.Id, referenceType: "ServiceIntake");
            }
            else if (dto.Status == "IN_REPAIR")
            {
                await _notificationService.CreateNotificationAsync(
                    $"Asset Sent for Repair — {intake.IntakeNumber}",
                    $"{assetName} is now being repaired. Status: In Repair.",
                    "ServiceIntake", "BRANCH",
                    targetBranchId: intake.BranchId,
                    referenceId: intake.Id, referenceType: "ServiceIntake");
            }

            return await GetIntakeByIdAsync(intakeId);
        }

        // ── On-Site Repair ──

        public async Task<ServiceIntakeDto?> AssignTechnicianAsync(int intakeId, AssignTechnicianDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;

            var item = await _unitOfWork.Repository<ServiceIntakeItem>().GetByIdAsync(dto.ItemId);
            if (item == null || item.ServiceIntakeId != intakeId)
                throw new InvalidOperationException("Item not found in this intake.");
            if (item.ServiceType != ServiceTypes.OnSiteRepair)
                throw new InvalidOperationException("Item is not an On-Site Repair type.");

            var tech = await _unitOfWork.Repository<Technician>().GetByIdAsync(dto.TechnicianId);
            if (tech == null) throw new InvalidOperationException("Technician not found.");

            item.TechnicianId = dto.TechnicianId;
            item.ScheduledVisitDate = dto.ScheduledVisitDate;
            item.ItemStatus = ServiceIntakeItemStatuses.TechnicianAssigned;

            // Mark the damaged asset unit as InRepair
            if (item.DamagedAssetUnitId.HasValue)
            {
                var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                if (unit != null)
                {
                    unit.Status = "InRepair";
                    await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);
                }
            }

            await _unitOfWork.Repository<ServiceIntakeItem>().UpdateAsync(item);

            if (intake.Status == ServiceIntakeStatuses.Approved || intake.Status == ServiceIntakeStatuses.PartiallyApproved)
                intake.Status = ServiceIntakeStatuses.InProgress;
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();

            // Notify the sub-branch about technician visit
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
            var visitDateStr = dto.ScheduledVisitDate?.ToString("dd MMM yyyy") ?? "TBD";
            await _notificationService.CreateNotificationAsync(
                $"Technician Assigned — {intake.IntakeNumber}",
                $"Technician {tech.Name} ({tech.Phone ?? "N/A"}) assigned for on-site repair of {asset?.AssetName ?? "asset"}. Scheduled visit: {visitDateStr}.",
                "ServiceIntake",
                "BRANCH",
                targetBranchId: intake.BranchId,
                referenceId: intake.Id,
                referenceType: "ServiceIntake"
            );

            return await GetIntakeByIdAsync(intakeId);
        }

        public async Task<ServiceIntakeDto?> UpdateOnSiteRepairAsync(int intakeId, UpdateOnSiteRepairDto dto)
        {
            var intake = await _unitOfWork.Repository<ServiceIntake>().GetByIdAsync(intakeId);
            if (intake == null) return null;

            var item = await _unitOfWork.Repository<ServiceIntakeItem>().GetByIdAsync(dto.ItemId);
            if (item == null || item.ServiceIntakeId != intakeId)
                throw new InvalidOperationException("Item not found in this intake.");
            if (item.ServiceType != ServiceTypes.OnSiteRepair)
                throw new InvalidOperationException("Item is not an On-Site Repair type.");

            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            switch (dto.Status)
            {
                case "ONSITE_IN_PROGRESS":
                    item.ItemStatus = ServiceIntakeItemStatuses.OnSiteInProgress;
                    item.ActualVisitDate = dto.ActualVisitDate ?? DateTime.UtcNow;
                    if (dto.TechnicianNotes != null) item.TechnicianNotes = dto.TechnicianNotes;
                    break;

                case "ONSITE_COMPLETED":
                    item.ItemStatus = ServiceIntakeItemStatuses.OnSiteCompleted;
                    if (dto.TechnicianNotes != null) item.TechnicianNotes = dto.TechnicianNotes;
                    if (item.DamagedAssetUnitId.HasValue)
                    {
                        var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(item.DamagedAssetUnitId.Value);
                        if (unit != null)
                        {
                            unit.Status = "Available";
                            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                            await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                            {
                                CompanyId = companyId,
                                AssetUnitId = unit.Id,
                                EventType = "OnSiteRepairCompleted",
                                Description = $"On-site repair completed at Branch {intake.BranchId} (SI: {intake.IntakeNumber})",
                                BranchId = intake.BranchId
                            });
                        }
                    }
                    break;

                default:
                    throw new InvalidOperationException($"Invalid on-site repair status: {dto.Status}");
            }

            await _unitOfWork.Repository<ServiceIntakeItem>().UpdateAsync(item);
            UpdateIntakeCompletionStatus(intake, await _unitOfWork.Repository<ServiceIntakeItem>().GetAsync(i => i.ServiceIntakeId == intakeId));
            await _unitOfWork.Repository<ServiceIntake>().UpdateAsync(intake);
            await _unitOfWork.CompleteAsync();

            return await GetIntakeByIdAsync(intakeId);
        }

        // ── Technician CRUD ──

        public async Task<IEnumerable<TechnicianDto>> GetTechniciansAsync()
        {
            var technicians = await _unitOfWork.Repository<Technician>().GetAsync(t => t.IsActive);
            return technicians.Select(t => new TechnicianDto
            {
                Id = t.Id,
                Name = t.Name,
                Phone = t.Phone,
                Email = t.Email,
                Specialization = t.Specialization,
                IsActive = t.IsActive
            });
        }

        public async Task<TechnicianDto> CreateTechnicianAsync(CreateTechnicianDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");
            var technician = new Technician
            {
                CompanyId = companyId,
                Name = dto.Name,
                Phone = dto.Phone,
                Email = dto.Email,
                Specialization = dto.Specialization,
                IsActive = true
            };
            await _unitOfWork.Repository<Technician>().AddAsync(technician);
            await _unitOfWork.CompleteAsync();

            return new TechnicianDto
            {
                Id = technician.Id,
                Name = technician.Name,
                Phone = technician.Phone,
                Email = technician.Email,
                Specialization = technician.Specialization,
                IsActive = technician.IsActive
            };
        }

        public async Task<TechnicianDto?> UpdateTechnicianAsync(int id, CreateTechnicianDto dto)
        {
            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(id);
            if (technician == null) return null;

            technician.Name = dto.Name;
            technician.Phone = dto.Phone;
            technician.Email = dto.Email;
            technician.Specialization = dto.Specialization;
            await _unitOfWork.Repository<Technician>().UpdateAsync(technician);
            await _unitOfWork.CompleteAsync();

            return new TechnicianDto
            {
                Id = technician.Id,
                Name = technician.Name,
                Phone = technician.Phone,
                Email = technician.Email,
                Specialization = technician.Specialization,
                IsActive = technician.IsActive
            };
        }

        public async Task<bool> DeleteTechnicianAsync(int id)
        {
            var technician = await _unitOfWork.Repository<Technician>().GetByIdAsync(id);
            if (technician == null) return false;

            technician.IsActive = false;
            await _unitOfWork.Repository<Technician>().UpdateAsync(technician);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        // ── Helper: Check Intake Completion ──

        private void UpdateIntakeCompletionStatus(ServiceIntake intake, IEnumerable<ServiceIntakeItem> items)
        {
            var allTerminal = items.All(i =>
                i.ItemStatus == ServiceIntakeItemStatuses.Replaced ||
                i.ItemStatus == ServiceIntakeItemStatuses.Rejected ||
                i.ItemStatus == ServiceIntakeItemStatuses.Returned ||
                i.ItemStatus == ServiceIntakeItemStatuses.OnSiteCompleted);

            if (allTerminal)
                intake.Status = ServiceIntakeStatuses.Completed;
            else if (intake.Status != ServiceIntakeStatuses.InProgress)
                intake.Status = ServiceIntakeStatuses.InProgress;
        }

        private async Task<List<TransferImageDto>> GetFirstShareImages(int branchId, int assetMasterId)
        {
            // Find transfers of this asset master to this branch
            var movements = await _unitOfWork.Repository<AssetMovementRequest>()
                .GetAsync(m => m.TargetBranchId == branchId && m.AssetMasterId == assetMasterId, false, "TransferImages");
            
            // Collect all images from the movements (usually just one movement per branch stock share)
            return movements.SelectMany(m => m.TransferImages).Select(i => new TransferImageDto
            {
                Id = i.Id,
                AssetMovementRequestId = i.AssetMovementRequestId,
                AssetUnitId = i.AssetUnitId,
                ImageUrl = i.ImageUrl,
                Caption = i.Caption,
                UploadedAt = i.UploadedAt
            }).ToList();
        }
    }
}
