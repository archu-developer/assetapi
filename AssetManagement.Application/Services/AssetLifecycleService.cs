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
    public class AssetLifecycleService : IAssetLifecycleService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public AssetLifecycleService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<AssetUnitListDto>> GetAllAssetUnitsAsync(int? branchId = null, string? status = null, int? assetMasterId = null)
        {
            var units = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => (branchId == null || u.BranchId == branchId) &&
                     (status == null || u.Status == status) &&
                     (assetMasterId == null || u.AssetMasterId == assetMasterId),
                false, "AssetMaster,Branch");

            return units.OrderByDescending(u => u.CreatedAt).Select(u => new AssetUnitListDto
            {
                Id = u.Id,
                SerialNumber = u.SerialNumber,
                AssetMasterId = u.AssetMasterId,
                AssetName = u.AssetMaster?.AssetName ?? "",
                AssetNumber = u.AssetMaster?.AssetNumber ?? "",
                Status = u.Status,
                PurchaseType = u.PurchaseType,
                BranchId = u.BranchId,
                BranchName = u.Branch?.Name ?? "",
                InsuranceProvider = u.InsuranceProvider,
                InsurancePolicyNumber = u.InsurancePolicyNumber,
                InsuranceStartDate = u.InsuranceStartDate,
                InsuranceEndDate = u.InsuranceEndDate,
                WarrantyProvider = u.WarrantyProvider,
                WarrantyStartDate = u.WarrantyStartDate,
                WarrantyEndDate = u.WarrantyEndDate,
                UnitCost = u.AssetMaster?.WeightedAverageCost ?? 0,
                CreatedAt = u.CreatedAt
            }).ToList();
        }

        public async Task<AssetUnitDetailDto?> GetAssetUnitDetailAsync(int assetUnitId)
        {
            var units = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => u.Id == assetUnitId, false, "AssetMaster,Branch");
            var unit = units.FirstOrDefault();
            if (unit == null) return null;

            var today = DateTime.UtcNow.Date;

            // Get lifecycle events
            var events = await _unitOfWork.Repository<AssetLifecycleEvent>()
                .GetAsync(e => e.AssetUnitId == assetUnitId);
            var eventDtos = new List<AssetLifecycleEventDto>();
            foreach (var e in events.OrderByDescending(e => e.CreatedAt))
            {
                string? branchName = null;
                if (e.BranchId.HasValue)
                {
                    var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(e.BranchId.Value);
                    branchName = branch?.Name;
                }
                eventDtos.Add(new AssetLifecycleEventDto
                {
                    Id = e.Id,
                    AssetUnitId = e.AssetUnitId,
                    EventType = e.EventType,
                    Description = e.Description,
                    BranchId = e.BranchId,
                    BranchName = branchName,
                    CreatedAt = e.CreatedAt
                });
            }

            // Get transfer images
            var images = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.AssetUnitId == assetUnitId);
            var imageDtos = images.Select(i => new TransferImageDto
            {
                Id = i.Id,
                AssetMovementRequestId = i.AssetMovementRequestId,
                AssetUnitId = i.AssetUnitId,
                ImageUrl = i.ImageUrl,
                Caption = i.Caption,
                UploadedAt = i.UploadedAt
            }).ToList();

            // Get rental history
            var rentals = await _unitOfWork.Repository<RentalAgreement>()
                .GetAsync(r => r.AssetUnitId == assetUnitId, false, "Vendor");
            var rentalDtos = rentals.OrderByDescending(r => r.CreatedAt).Select(r => new RentalAgreementDto
            {
                Id = r.Id,
                AssetUnitId = r.AssetUnitId,
                SerialNumber = unit.SerialNumber,
                AssetName = unit.AssetMaster?.AssetName ?? "",
                VendorId = r.VendorId,
                VendorName = r.Vendor?.VendorName ?? "",
                RentalStartDate = r.RentalStartDate,
                RentalEndDate = r.RentalEndDate,
                MonthlyAmount = r.MonthlyAmount,
                PenaltyAmount = r.PenaltyAmount,
                Status = r.Status,
                RemainingDays = (r.RentalEndDate.Date - today).Days,
                InspectionNotes = r.InspectionNotes,
                ReturnedAt = r.ReturnedAt,
                CreatedAt = r.CreatedAt
            }).ToList();

            // Get EMI schedules
            var emiSchedules = await _unitOfWork.Repository<EmiSchedule>()
                .GetAsync(e => e.AssetUnitId == assetUnitId, false, "Vendor,Payments");
            var emiDtos = new List<EmiScheduleDto>();
            foreach (var emi in emiSchedules.OrderByDescending(e => e.CreatedAt))
            {
                var payments = await _unitOfWork.Repository<EmiPayment>()
                    .GetAsync(p => p.EmiScheduleId == emi.Id);
                emiDtos.Add(MapEmiScheduleToDto(emi, payments.ToList(), unit));
            }

            // Get insurance and warranty history
            var insuranceHistories = await _unitOfWork.Repository<AssetUnitInsuranceHistory>()
                .GetAsync(h => h.AssetUnitId == assetUnitId);
            var insuranceHistoryDtos = insuranceHistories
                .OrderByDescending(h => h.ArchivedAt)
                .Select(h => new AssetUnitInsuranceHistoryDto
                {
                    Id = h.Id,
                    InsuranceProvider = h.InsuranceProvider,
                    InsurancePolicyNumber = h.InsurancePolicyNumber,
                    InsuranceStartDate = h.InsuranceStartDate,
                    InsuranceEndDate = h.InsuranceEndDate,
                    ArchivedAt = h.ArchivedAt,
                    Remarks = h.Remarks
                }).ToList();

            var warrantyHistories = await _unitOfWork.Repository<AssetUnitWarrantyHistory>()
                .GetAsync(h => h.AssetUnitId == assetUnitId);
            var warrantyHistoryDtos = warrantyHistories
                .OrderByDescending(h => h.ArchivedAt)
                .Select(h => new AssetUnitWarrantyHistoryDto
                {
                    Id = h.Id,
                    WarrantyProvider = h.WarrantyProvider,
                    WarrantyStartDate = h.WarrantyStartDate,
                    WarrantyEndDate = h.WarrantyEndDate,
                    ArchivedAt = h.ArchivedAt,
                    Remarks = h.Remarks
                }).ToList();

            return new AssetUnitDetailDto
            {
                Id = unit.Id,
                SerialNumber = unit.SerialNumber,
                AssetMasterId = unit.AssetMasterId,
                AssetName = unit.AssetMaster?.AssetName ?? "",
                AssetNumber = unit.AssetMaster?.AssetNumber ?? "",
                Status = unit.Status,
                PurchaseType = unit.PurchaseType,
                BranchId = unit.BranchId,
                BranchName = unit.Branch?.Name ?? "",
                InsuranceProvider = unit.InsuranceProvider,
                InsurancePolicyNumber = unit.InsurancePolicyNumber,
                InsuranceStartDate = unit.InsuranceStartDate,
                InsuranceEndDate = unit.InsuranceEndDate,
                InsuranceRemainingDays = unit.InsuranceEndDate.HasValue ? (unit.InsuranceEndDate.Value.Date - today).Days : null,
                WarrantyProvider = unit.WarrantyProvider,
                WarrantyStartDate = unit.WarrantyStartDate,
                WarrantyEndDate = unit.WarrantyEndDate,
                WarrantyRemainingDays = unit.WarrantyEndDate.HasValue ? (unit.WarrantyEndDate.Value.Date - today).Days : null,
                CreatedAt = unit.CreatedAt,
                TransferImages = imageDtos,
                LifecycleEvents = eventDtos,
                RentalHistory = rentalDtos,
                EmiSchedules = emiDtos,
                ServiceHistory = new List<ServiceHistoryDto>(),
                InsuranceHistories = insuranceHistoryDtos,
                WarrantyHistories = warrantyHistoryDtos
            };
        }

        public async Task<IEnumerable<AssetUnitListDto>> GetBranchAssetUnitsAsync(int branchId)
        {
            return await GetAllAssetUnitsAsync(branchId);
        }

        public async Task LogEventAsync(int assetUnitId, string eventType, string description, int? branchId = null, int? performedById = null)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;
            var evt = new AssetLifecycleEvent
            {
                CompanyId = companyId,
                AssetUnitId = assetUnitId,
                EventType = eventType,
                Description = description,
                BranchId = branchId,
                PerformedById = performedById,
                CreatedAt = DateTime.UtcNow
            };
            await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(evt);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<IEnumerable<AssetLifecycleEventDto>> GetLifecycleEventsAsync(int assetUnitId)
        {
            var events = await _unitOfWork.Repository<AssetLifecycleEvent>()
                .GetAsync(e => e.AssetUnitId == assetUnitId);
            var result = new List<AssetLifecycleEventDto>();
            foreach (var e in events.OrderByDescending(e => e.CreatedAt))
            {
                string? branchName = null;
                if (e.BranchId.HasValue)
                {
                    var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(e.BranchId.Value);
                    branchName = branch?.Name;
                }
                result.Add(new AssetLifecycleEventDto
                {
                    Id = e.Id,
                    AssetUnitId = e.AssetUnitId,
                    EventType = e.EventType,
                    Description = e.Description,
                    BranchId = e.BranchId,
                    BranchName = branchName,
                    CreatedAt = e.CreatedAt
                });
            }
            return result;
        }

        public async Task<AssetUnitDetailDto?> ExtendInsuranceAsync(int assetUnitId, ExtendInsuranceDto dto, int adminUserId)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(assetUnitId);
            if (unit == null) return null;

            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Archive current insurance before extending
            if (unit.InsurancePolicyNumber != null || unit.InsuranceProvider != null)
            {
                await _unitOfWork.Repository<AssetUnitInsuranceHistory>().AddAsync(new AssetUnitInsuranceHistory
                {
                    CompanyId = companyId,
                    AssetUnitId = assetUnitId,
                    InsuranceProvider = unit.InsuranceProvider,
                    InsurancePolicyNumber = unit.InsurancePolicyNumber,
                    InsuranceStartDate = unit.InsuranceStartDate,
                    InsuranceEndDate = unit.InsuranceEndDate,
                    ArchivedAt = DateTime.UtcNow,
                    Remarks = "Extended via insurance extension"
                });
            }

            unit.InsuranceEndDate = dto.NewEndDate;
            if (!string.IsNullOrEmpty(dto.NewPolicyNumber))
                unit.InsurancePolicyNumber = dto.NewPolicyNumber;
            if (!string.IsNullOrEmpty(dto.InsuranceProvider))
                unit.InsuranceProvider = dto.InsuranceProvider;

            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

            // Log lifecycle event
            await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
            {
                CompanyId = companyId,
                AssetUnitId = assetUnitId,
                EventType = "InsuranceExtended",
                Description = $"Insurance extended to {dto.NewEndDate:yyyy-MM-dd}. Cost: {dto.ExtensionCost:C}",
                BranchId = unit.BranchId,
                PerformedById = adminUserId
            });

            await _unitOfWork.CompleteAsync();
            return await GetAssetUnitDetailAsync(assetUnitId);
        }

        public async Task<AssetUnitDetailDto?> UpdateAssetUnitInsuranceAsync(int assetUnitId, UpdateAssetUnitInsuranceDto dto)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(assetUnitId);
            if (unit == null) return null;

            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Archive old insurance if it had a policy number or provider
            bool insuranceChanged = unit.InsurancePolicyNumber != dto.InsurancePolicyNumber ||
                                    unit.InsuranceProvider != dto.InsuranceProvider ||
                                    unit.InsuranceStartDate != dto.InsuranceStartDate ||
                                    unit.InsuranceEndDate != dto.InsuranceEndDate;
            if (insuranceChanged && (unit.InsurancePolicyNumber != null || unit.InsuranceProvider != null))
            {
                await _unitOfWork.Repository<AssetUnitInsuranceHistory>().AddAsync(new AssetUnitInsuranceHistory
                {
                    CompanyId = companyId,
                    AssetUnitId = assetUnitId,
                    InsuranceProvider = unit.InsuranceProvider,
                    InsurancePolicyNumber = unit.InsurancePolicyNumber,
                    InsuranceStartDate = unit.InsuranceStartDate,
                    InsuranceEndDate = unit.InsuranceEndDate,
                    ArchivedAt = DateTime.UtcNow,
                    Remarks = "Replaced by direct edit"
                });
            }

            // Archive old warranty if changed
            bool warrantyChanged = unit.WarrantyProvider != dto.WarrantyProvider ||
                                   unit.WarrantyStartDate != dto.WarrantyStartDate ||
                                   unit.WarrantyEndDate != dto.WarrantyEndDate;
            if (warrantyChanged && (unit.WarrantyProvider != null || unit.WarrantyEndDate != null))
            {
                await _unitOfWork.Repository<AssetUnitWarrantyHistory>().AddAsync(new AssetUnitWarrantyHistory
                {
                    CompanyId = companyId,
                    AssetUnitId = assetUnitId,
                    WarrantyProvider = unit.WarrantyProvider,
                    WarrantyStartDate = unit.WarrantyStartDate,
                    WarrantyEndDate = unit.WarrantyEndDate,
                    ArchivedAt = DateTime.UtcNow,
                    Remarks = "Replaced by direct edit"
                });
            }

            // Apply new values
            unit.InsuranceProvider = dto.InsuranceProvider;
            unit.InsurancePolicyNumber = dto.InsurancePolicyNumber;
            unit.InsuranceStartDate = dto.InsuranceStartDate;
            unit.InsuranceEndDate = dto.InsuranceEndDate;
            unit.WarrantyProvider = dto.WarrantyProvider;
            unit.WarrantyStartDate = dto.WarrantyStartDate;
            unit.WarrantyEndDate = dto.WarrantyEndDate;

            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);
            await _unitOfWork.CompleteAsync();
            return await GetAssetUnitDetailAsync(assetUnitId);
        }

        public async Task<bool> UpdateAssetUnitStatusAsync(int assetUnitId, string status, string reason, int adminUserId)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(assetUnitId);
            if (unit == null) return false;

            var oldStatus = unit.Status;
            unit.Status = status;

            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

            var companyId = _tenantService.GetCompanyId() ?? 1;
            await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
            {
                CompanyId = companyId,
                AssetUnitId = assetUnitId,
                EventType = status == "Retired" ? "Retired" : "StatusChanged",
                Description = $"Status changed from {oldStatus} to {status}. Reason: {reason}",
                BranchId = unit.BranchId,
                PerformedById = adminUserId
            });

            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<AdminDashboardDto> GetAdminDashboardAsync()
        {
            var today = DateTime.UtcNow.Date;

            // Asset requests
            var requests = await _unitOfWork.Repository<AssetRequest>()
                .GetAsync(r => r.Status == "SUBMITTED" || r.Status == "UNDER_REVIEW");
            var newAssetRequests = requests.Count;

            // Pending transfers
            var transfers = await _unitOfWork.Repository<AssetMovementRequest>()
                .GetAsync(t => t.Status == "APPROVED" || t.Status == "DISPATCHED");
            var pendingTransfers = transfers.Count;

            // Service intakes
            var intakes = await _unitOfWork.Repository<ServiceIntake>()
                .GetAsync(i => i.Status == "SUBMITTED" || i.Status == "UNDER_REVIEW");
            var serviceIntakeRequests = intakes.Count;

            // Insurance expiry (within 90 days)
            var insuranceAlerts = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(u => u.InsuranceEndDate != null && u.InsuranceEndDate <= today.AddDays(90));
            var insuranceExpiryAlerts = insuranceAlerts.Count;

            // EMI due alerts
            var overduePayments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.Status == "Pending" && p.DueDate < today);
            var emiDueAlerts = overduePayments.Count;

            // Rental expiry (within 30 days)
            var expiringRentals = await _unitOfWork.Repository<RentalAgreement>()
                .GetAsync(r => r.Status == "Active" && r.RentalEndDate <= today.AddDays(30));
            var rentalExpiryAlerts = expiringRentals.Count;

            // Revenue calculations
            var emiPayments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.Status == "Paid");
            var emiRevenue = emiPayments.Sum(p => p.Amount + p.PenaltyAmount);

            var rentals = await _unitOfWork.Repository<RentalAgreement>().GetAllAsync();
            var rentalRevenue = rentals.Where(r => r.Status != "Active").Sum(r => r.MonthlyAmount * (decimal)Math.Ceiling((r.ReturnedAt ?? r.RentalEndDate).Subtract(r.RentalStartDate).TotalDays / 30.0));
            var penaltyRevenue = rentals.Sum(r => r.PenaltyAmount) + emiPayments.Sum(p => p.PenaltyAmount);

            // Asset unit stats
            var allUnits = await _unitOfWork.Repository<AssetUnit>().GetAllAsync();
            var totalUnits = allUnits.Count;
            var available = allUnits.Count(u => u.Status == "Available");
            var transferred = allUnits.Count(u => u.Status == "Transferred" || u.Status == "Assigned");
            var inService = allUnits.Count(u => u.Status == "InService");
            var retired = allUnits.Count(u => u.Status == "Retired");

            // Sales revenue from stock transactions
            var salesTransactions = await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.Type == TransactionType.Sale);
            var salesRevenue = salesTransactions.Sum(t => Math.Abs(t.Quantity) * t.UnitPrice);

            return new AdminDashboardDto
            {
                NewAssetRequests = newAssetRequests,
                PendingTransfers = pendingTransfers,
                ServiceIntakeRequests = serviceIntakeRequests,
                InsuranceExpiryAlerts = insuranceExpiryAlerts,
                EmiDueAlerts = emiDueAlerts,
                RentalExpiryAlerts = rentalExpiryAlerts,
                TotalRevenue = salesRevenue + emiRevenue + rentalRevenue + penaltyRevenue,
                AssetSalesRevenue = salesRevenue,
                EmiPaymentsRevenue = emiRevenue,
                RentalPaymentsRevenue = rentalRevenue,
                InsuranceExtensionsRevenue = 0,
                PenaltyChargesRevenue = penaltyRevenue,
                TotalAssetUnits = totalUnits,
                AvailableUnits = available,
                TransferredUnits = transferred,
                InServiceUnits = inService,
                RetiredUnits = retired
            };
        }

        private EmiScheduleDto MapEmiScheduleToDto(EmiSchedule emi, List<EmiPayment> payments, AssetUnit unit)
        {
            return new EmiScheduleDto
            {
                Id = emi.Id,
                AssetUnitId = emi.AssetUnitId,
                SerialNumber = unit.SerialNumber,
                AssetName = unit.AssetMaster?.AssetName ?? "",
                VendorId = emi.VendorId,
                VendorName = emi.Vendor?.VendorName ?? "",
                TotalInstallments = emi.TotalInstallments,
                TotalAmount = emi.TotalAmount,
                MonthlyAmount = emi.MonthlyAmount,
                Status = emi.Status,
                PaidCount = payments.Count(p => p.Status == "Paid"),
                OverdueCount = payments.Count(p => p.Status == "Overdue" || (p.Status == "Pending" && p.DueDate < DateTime.UtcNow.Date)),
                TotalPaid = payments.Where(p => p.Status == "Paid").Sum(p => p.Amount + p.PenaltyAmount),
                TotalPending = payments.Where(p => p.Status != "Paid").Sum(p => p.Amount),
                Payments = payments.OrderBy(p => p.InstallmentNumber).Select(p => new EmiPaymentDto
                {
                    Id = p.Id,
                    InstallmentNumber = p.InstallmentNumber,
                    DueDate = p.DueDate,
                    Amount = p.Amount,
                    PenaltyAmount = p.PenaltyAmount,
                    Status = p.Status == "Pending" && p.DueDate < DateTime.UtcNow.Date ? "Overdue" : p.Status,
                    PaidAt = p.PaidAt
                }).ToList(),
                CreatedAt = emi.CreatedAt
            };
        }
    }
}
