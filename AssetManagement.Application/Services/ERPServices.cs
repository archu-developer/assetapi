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
    // ─────────────────────────────────────────────────────────────────────────
    // VendorService
    // ─────────────────────────────────────────────────────────────────────────
    public class VendorService : IVendorService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public VendorService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<VendorDto>> GetAllVendorsAsync(string? status = null)
        {
            var vendors = await _uow.Repository<Vendor>().GetAsync(
                v => status == null || v.Status == status);
            return vendors.OrderByDescending(v => v.CreatedAt).Select(MapToDto);
        }

        public async Task<VendorDto?> GetVendorByIdAsync(int id)
        {
            var list = await _uow.Repository<Vendor>().GetAsync(v => v.Id == id);
            var v = list.FirstOrDefault();
            return v == null ? null : MapToDto(v);
        }

        public async Task<VendorDto> CreateVendorAsync(CreateVendorDto dto, int createdByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var vendor = new Vendor
            {
                CompanyId = companyId,
                VendorName = dto.VendorName,
                VendorCategory = dto.VendorCategory,
                ContactPerson = dto.ContactPerson,
                Phone = dto.Phone,
                Email = dto.Email,
                Address = dto.Address,
                GSTNumber = dto.GSTNumber,
                Status = "Active",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdByUserId.ToString()
            };
            await _uow.Repository<Vendor>().AddAsync(vendor);
            await _uow.CompleteAsync();
            return MapToDto(vendor);
        }

        public async Task<VendorDto?> UpdateVendorAsync(int id, UpdateVendorDto dto)
        {
            var list = await _uow.Repository<Vendor>().GetAsync(v => v.Id == id);
            var vendor = list.FirstOrDefault();
            if (vendor == null) return null;

            vendor.VendorName = dto.VendorName;
            vendor.VendorCategory = dto.VendorCategory;
            vendor.ContactPerson = dto.ContactPerson;
            vendor.Phone = dto.Phone;
            vendor.Email = dto.Email;
            vendor.Address = dto.Address;
            vendor.GSTNumber = dto.GSTNumber;
            vendor.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<Vendor>().UpdateAsync(vendor);
            await _uow.CompleteAsync();
            return MapToDto(vendor);
        }

        public async Task<bool> ToggleVendorStatusAsync(int id)
        {
            var list = await _uow.Repository<Vendor>().GetAsync(v => v.Id == id);
            var vendor = list.FirstOrDefault();
            if (vendor == null) return false;

            vendor.Status = vendor.Status == "Active" ? "Inactive" : "Active";
            vendor.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<Vendor>().UpdateAsync(vendor);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<bool> DeleteVendorAsync(int id)
        {
            var list = await _uow.Repository<Vendor>().GetAsync(v => v.Id == id);
            var vendor = list.FirstOrDefault();
            if (vendor == null) return false;

            vendor.IsDeleted = true;
            vendor.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<Vendor>().UpdateAsync(vendor);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<VendorAssetDto>> GetVendorAssetsAsync(int vendorId)
        {
            var list = await _uow.Repository<VendorAsset>().GetAsync(
                va => va.VendorId == vendorId, false, "AssetMaster");
            return list.OrderBy(va => va.AssetMaster?.AssetName).Select(MapVendorAssetToDto);
        }

        public async Task<VendorAssetDto> AddVendorAssetAsync(int vendorId, AddVendorAssetDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            // Prevent duplicate
            var existing = await _uow.Repository<VendorAsset>().GetAsync(
                va => va.VendorId == vendorId && va.AssetMasterId == dto.AssetMasterId);
            if (existing.Any())
                throw new InvalidOperationException("This asset is already linked to the vendor.");

            var va = new VendorAsset
            {
                CompanyId = companyId,
                VendorId = vendorId,
                AssetMasterId = dto.AssetMasterId,
                UnitPrice = dto.UnitPrice,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow
            };
            await _uow.Repository<VendorAsset>().AddAsync(va);
            await _uow.CompleteAsync();

            var withInclude = await _uow.Repository<VendorAsset>().GetAsync(x => x.Id == va.Id, false, "AssetMaster");
            return MapVendorAssetToDto(withInclude.First());
        }

        public async Task<bool> RemoveVendorAssetAsync(int vendorId, int assetMasterId)
        {
            var list = await _uow.Repository<VendorAsset>().GetAsync(
                va => va.VendorId == vendorId && va.AssetMasterId == assetMasterId);
            var va = list.FirstOrDefault();
            if (va == null) return false;
            va.IsDeleted = true;
            va.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<VendorAsset>().UpdateAsync(va);
            await _uow.CompleteAsync();
            return true;
        }

        private static VendorDto MapToDto(Vendor v) => new VendorDto
        {
            Id = v.Id,
            VendorName = v.VendorName,
            VendorCategory = v.VendorCategory,
            ContactPerson = v.ContactPerson,
            Phone = v.Phone,
            Email = v.Email,
            Address = v.Address,
            GSTNumber = v.GSTNumber,
            Status = v.Status,
            CreatedAt = v.CreatedAt
        };

        private static VendorAssetDto MapVendorAssetToDto(VendorAsset va) => new VendorAssetDto
        {
            Id = va.Id,
            VendorId = va.VendorId,
            AssetMasterId = va.AssetMasterId,
            AssetName = va.AssetMaster?.AssetName ?? string.Empty,
            AssetNumber = va.AssetMaster?.AssetNumber ?? string.Empty,
            UnitPrice = va.UnitPrice,
            Notes = va.Notes
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // VendorContractService
    // ─────────────────────────────────────────────────────────────────────────
    public class VendorContractService : IVendorContractService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public VendorContractService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<VendorContractDto>> GetAllContractsAsync(int? vendorId = null, string? status = null)
        {
            var contracts = await _uow.Repository<VendorContract>().GetAsync(
                c => (vendorId == null || c.VendorId == vendorId) &&
                     (status == null || c.Status == status),
                false, "Vendor,ReviewedBy");
            return contracts.OrderByDescending(c => c.CreatedAt).Select(MapToDto);
        }

        public async Task<VendorContractDto?> GetContractByIdAsync(int id)
        {
            var list = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == id, false, "Vendor,ReviewedBy");
            var c = list.FirstOrDefault();
            return c == null ? null : MapToDto(c);
        }

        public async Task<VendorContractDto> CreateContractAsync(CreateVendorContractDto dto, int createdByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var contract = new VendorContract
            {
                CompanyId = companyId,
                VendorId = dto.VendorId,
                ContractName = dto.ContractName,
                ContractNumber = dto.ContractNumber,
                ContractStartDate = dto.ContractStartDate,
                ContractEndDate = dto.ContractEndDate,
                ContractAmount = dto.ContractAmount,
                BillingCycle = dto.BillingCycle,
                CustomIntervalDays = dto.CustomIntervalDays,
                Notes = dto.Notes,
                Status = "Submitted",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdByUserId.ToString()
            };
            await _uow.Repository<VendorContract>().AddAsync(contract);
            await _uow.CompleteAsync();
            // Auto-generate payment schedule
            await GenerateVendorContractScheduleInternal(contract, companyId);
            return MapToDto(contract);
        }

        public async Task<VendorContractDto?> ReviewContractAsync(int id, ReviewVendorContractDto dto, int reviewedByUserId)
        {
            var list = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == id, false, "Vendor,ReviewedBy");
            var contract = list.FirstOrDefault();
            if (contract == null) return null;

            contract.Status = dto.Action; // Approved or Rejected
            contract.ReviewedById = reviewedByUserId;
            contract.ReviewedAt = DateTime.UtcNow;
            contract.ReviewRemarks = dto.ReviewRemarks;
            contract.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<VendorContract>().UpdateAsync(contract);
            await _uow.CompleteAsync();
            return MapToDto(contract);
        }

        public async Task<VendorContractDto?> UpdateContractAsync(int id, CreateVendorContractDto dto)
        {
            var list = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == id, false, "Vendor,ReviewedBy");
            var contract = list.FirstOrDefault();
            if (contract == null) return null;

            contract.VendorId = dto.VendorId;
            contract.ContractName = dto.ContractName;
            contract.ContractNumber = dto.ContractNumber;
            contract.ContractStartDate = dto.ContractStartDate;
            contract.ContractEndDate = dto.ContractEndDate;
            contract.ContractAmount = dto.ContractAmount;
            contract.BillingCycle = dto.BillingCycle;
            contract.CustomIntervalDays = dto.CustomIntervalDays;
            contract.Notes = dto.Notes;
            contract.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<VendorContract>().UpdateAsync(contract);
            await _uow.CompleteAsync();

            // Re-load with navigation properties
            var updated = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == id, false, "Vendor,ReviewedBy");
            return updated.Select(MapToDto).FirstOrDefault();
        }

        public async Task<bool> DeleteContractAsync(int id)
        {
            var list = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == id);
            var contract = list.FirstOrDefault();
            if (contract == null) return false;

            contract.IsDeleted = true;
            contract.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<VendorContract>().UpdateAsync(contract);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<VendorContractPaymentScheduleDto>> GetContractPaymentSchedulesAsync(int contractId)
        {
            var schedules = await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s => s.VendorContractId == contractId, false, "VendorContract,VendorContract.Vendor");
            return schedules.OrderBy(s => s.InstallmentNumber).Select(MapScheduleToDto);
        }

        public async Task<IEnumerable<VendorContractPaymentScheduleDto>> GenerateContractPaymentScheduleAsync(int contractId)
        {
            var contractList = await _uow.Repository<VendorContract>().GetAsync(c => c.Id == contractId, false, "Vendor");
            var contract = contractList.FirstOrDefault() ?? throw new InvalidOperationException("Contract not found.");

            // Soft-delete all existing schedules
            var existing = (await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s => s.VendorContractId == contractId)).ToList();
            if (existing.Count > 0)
            {
                foreach (var s in existing)
                {
                    s.IsDeleted = true;
                    await _uow.Repository<VendorContractPaymentSchedule>().UpdateAsync(s);
                }
                await _uow.CompleteAsync();
            }

            var companyId = _tenantService.GetCompanyId() ?? 1;
            await GenerateVendorContractScheduleInternal(contract, companyId);

            var newSchedules = await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s => s.VendorContractId == contractId, false, "VendorContract,VendorContract.Vendor");
            return newSchedules.OrderBy(s => s.InstallmentNumber).Select(MapScheduleToDto);
        }

        private async Task GenerateVendorContractScheduleInternal(VendorContract contract, int companyId)
        {
            var intervalDays = contract.BillingCycle switch
            {
                "Monthly"    => 30,
                "Quarterly"  => 90,
                "HalfYearly" => 180,
                "Yearly"     => 365,
                "Custom"     => contract.CustomIntervalDays ?? 30,
                _            => 30
            };

            var totalDays = (contract.ContractEndDate.Date - contract.ContractStartDate.Date).TotalDays;
            var count = Math.Max(1, (int)Math.Round(totalDays / intervalDays));
            var installmentAmount = Math.Round(contract.ContractAmount / count, 2);

            for (int i = 1; i <= count; i++)
            {
                var dueDate = contract.ContractStartDate.AddDays(intervalDays * (i - 1));
                if (dueDate > contract.ContractEndDate) break;
                await _uow.Repository<VendorContractPaymentSchedule>().AddAsync(new VendorContractPaymentSchedule
                {
                    CompanyId = companyId,
                    VendorContractId = contract.Id,
                    InstallmentNumber = i,
                    DueDate = dueDate,
                    Amount = installmentAmount,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _uow.CompleteAsync();
        }

        public async Task<VendorContractPaymentScheduleDto?> MarkContractPaymentPaidAsync(int scheduleId)
        {
            var list = await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s => s.Id == scheduleId, false, "VendorContract,VendorContract.Vendor");
            var schedule = list.FirstOrDefault();
            if (schedule == null) return null;

            schedule.Status = "Paid";
            schedule.PaidDate = DateTime.UtcNow;
            schedule.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<VendorContractPaymentSchedule>().UpdateAsync(schedule);
            await _uow.CompleteAsync();
            return MapScheduleToDto(schedule);
        }

        public async Task<IEnumerable<VendorContractPaymentScheduleDto>> GetUpcomingContractPaymentsAsync(int daysAhead = 30)
        {
            var today = DateTime.UtcNow.Date;
            var cutoff = today.AddDays(daysAhead + 1); // +1 to include end-of-day
            var schedules = await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s => s.Status == "Pending" && s.DueDate < cutoff, false, "VendorContract,VendorContract.Vendor");
            return schedules.OrderBy(s => s.DueDate).Select(s =>
            {
                var dto = MapScheduleToDto(s);
                if (s.DueDate < today) dto.Status = "Overdue";
                return dto;
            });
        }

        public async Task<IEnumerable<VendorContractPaymentScheduleDto>> GetContractPaymentHistoryAsync(int? vendorId = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var schedules = await _uow.Repository<VendorContractPaymentSchedule>()
                .GetAsync(s =>
                    (vendorId == null || s.VendorContract.VendorId == vendorId) &&
                    (status == null || s.Status == status) &&
                    (fromDate == null || s.DueDate >= fromDate.Value.Date) &&
                    (toDate == null || s.DueDate < toDate.Value.Date.AddDays(1)),
                    false, "VendorContract,VendorContract.Vendor");
            return schedules.OrderByDescending(s => s.DueDate).Select(MapScheduleToDto);
        }

        private static VendorContractPaymentScheduleDto MapScheduleToDto(VendorContractPaymentSchedule s) =>
            new VendorContractPaymentScheduleDto
            {
                Id = s.Id,
                VendorContractId = s.VendorContractId,
                ContractName = s.VendorContract?.ContractName ?? "",
                VendorName = s.VendorContract?.Vendor?.VendorName ?? "",
                InstallmentNumber = s.InstallmentNumber,
                DueDate = s.DueDate,
                Amount = s.Amount,
                Status = s.Status,
                PaidDate = s.PaidDate,
                Notes = s.Notes,
                CreatedAt = s.CreatedAt
            };

        private static VendorContractDto MapToDto(VendorContract c) => new VendorContractDto
        {
            Id = c.Id,
            VendorId = c.VendorId,
            VendorName = c.Vendor?.VendorName ?? string.Empty,
            ContractName = c.ContractName,
            ContractNumber = c.ContractNumber,
            ContractStartDate = c.ContractStartDate,
            ContractEndDate = c.ContractEndDate,
            ContractAmount = c.ContractAmount,
            BillingCycle = c.BillingCycle,
            CustomIntervalDays = c.CustomIntervalDays,
            Status = c.Status,
            Notes = c.Notes,
            ReviewedByName = c.ReviewedBy != null ? c.ReviewedBy.Username : null,
            ReviewedAt = c.ReviewedAt,
            ReviewRemarks = c.ReviewRemarks,
            CreatedAt = c.CreatedAt
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AssetProcurementService
    // ─────────────────────────────────────────────────────────────────────────
    public class AssetProcurementService : IAssetProcurementService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public AssetProcurementService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<AssetProcurementDto>> GetAllProcurementsAsync(int? vendorId = null, string? paymentStatus = null)
        {
            var list = await _uow.Repository<AssetProcurement>().GetAsync(
                p => (vendorId == null || p.VendorId == vendorId) &&
                     (paymentStatus == null || p.PaymentStatus == paymentStatus),
                false, "Vendor,AssetMaster,ProcuredBy");
            return list.OrderByDescending(p => p.CreatedAt).Select(MapToDto);
        }

        public async Task<AssetProcurementDto?> GetProcurementByIdAsync(int id)
        {
            var list = await _uow.Repository<AssetProcurement>().GetAsync(p => p.Id == id, false, "Vendor,AssetMaster,ProcuredBy");
            var p = list.FirstOrDefault();
            return p == null ? null : MapToDto(p);
        }

        public async Task<AssetProcurementDto> CreateProcurementAsync(CreateAssetProcurementDto dto, int procuredByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var totalAmount = dto.Quantity * dto.UnitPrice;
            var procNumber = $"PROC-{DateTime.UtcNow:yyyyMMddHHmmss}";

            // Auto-generate invoice number: INV{yyyy}{MM}{NNNN}
            var now = DateTime.UtcNow;
            var prefix = $"INV{now:yyyyMM}";
            var existingThisMonth = await _uow.Repository<AssetProcurement>()
                .GetAsync(p => p.InvoiceNumber != null && p.InvoiceNumber.StartsWith(prefix));
            var invoiceNumber = $"{prefix}{(existingThisMonth.Count + 1):D4}";

            var proc = new AssetProcurement
            {
                CompanyId = companyId,
                ProcurementNumber = procNumber,
                VendorId = dto.VendorId,
                AssetMasterId = dto.AssetMasterId,
                Quantity = dto.Quantity,
                UnitPrice = dto.UnitPrice,
                TotalAmount = totalAmount,
                RemainingAmount = totalAmount,
                PaidAmount = 0,
                PaymentStatus = "PendingPayment",
                PurchaseDate = DateTime.UtcNow,
                InvoiceNumber = invoiceNumber,
                Notes = dto.Notes,
                ProcuredById = procuredByUserId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = procuredByUserId.ToString()
            };
            await _uow.Repository<AssetProcurement>().AddAsync(proc);
            await _uow.CompleteAsync();
            return MapToDto(proc);
        }

        public async Task<AssetProcurementDto?> UpdatePaymentAsync(int id, UpdatePaymentDto dto)
        {
            var list = await _uow.Repository<AssetProcurement>().GetAsync(p => p.Id == id, false, "Vendor,AssetMaster,ProcuredBy");
            var proc = list.FirstOrDefault();
            if (proc == null) return null;

            proc.PaidAmount += dto.AdditionalPayment;
            proc.RemainingAmount = proc.TotalAmount - proc.PaidAmount;
            if (!string.IsNullOrWhiteSpace(dto.PaymentStatus))
                proc.PaymentStatus = dto.PaymentStatus;
            else if (proc.RemainingAmount <= 0)
                proc.PaymentStatus = "FullyPaid";
            else if (proc.PaidAmount > 0)
                proc.PaymentStatus = "PartiallyPaid";

            proc.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AssetProcurement>().UpdateAsync(proc);
            await _uow.CompleteAsync();

            // Save payment history
            var companyId2 = _tenantService.GetCompanyId() ?? 1;
            var history = new ProcurementPaymentHistory
            {
                CompanyId = companyId2,
                ProcurementId = id,
                AmountPaid = dto.AdditionalPayment,
                TotalPaidAfter = proc.PaidAmount,
                RemainingAfter = proc.RemainingAmount,
                PaymentStatus = proc.PaymentStatus,
                Notes = dto.Notes,
                RecordedByUserId = int.TryParse(_tenantService.GetUserId(), out var uid) ? uid : 0,
                CreatedAt = DateTime.UtcNow
            };
            await _uow.Repository<ProcurementPaymentHistory>().AddAsync(history);
            await _uow.CompleteAsync();

            return MapToDto(proc);
        }

        public async Task<AssetProcurementDto?> ReceiveProcurementAsync(int id)
        {
            var list = await _uow.Repository<AssetProcurement>().GetAsync(p => p.Id == id, false, "Vendor,AssetMaster,ProcuredBy");
            var proc = list.FirstOrDefault();
            if (proc == null) return null;

            if (proc.DeliveryStatus == "Received")
                throw new InvalidOperationException("Assets have already been received for this procurement.");

            var companyId = proc.CompanyId;
            var assetMaster = proc.AssetMaster;

            // Find main branch (RK GROUPS)
            var allBranches = await _uow.Repository<Branch>().GetAsync(b => b.CompanyId == companyId);
            var mainBranch = allBranches.FirstOrDefault(b =>
                b.OrganizationType != null &&
                (b.OrganizationType.Equals("Main", StringComparison.OrdinalIgnoreCase) ||
                 b.OrganizationType.Equals("MainBranch", StringComparison.OrdinalIgnoreCase)));
            int targetBranchId = mainBranch?.Id ?? allBranches.FirstOrDefault()?.Id ?? 1;

            // Update BranchStock
            var stocks = await _uow.Repository<BranchStock>().GetAsync(
                bs => bs.AssetMasterId == assetMaster.Id && bs.BranchId == targetBranchId);
            var stock = stocks.FirstOrDefault();
            if (stock == null)
            {
                stock = new BranchStock
                {
                    CompanyId = companyId,
                    AssetMasterId = assetMaster.Id,
                    BranchId = targetBranchId,
                    AvailableQuantity = proc.Quantity,
                    MinimumStockLevel = 5,
                    RowVersion = new byte[8]
                };
                await _uow.Repository<BranchStock>().AddAsync(stock);
            }
            else
            {
                stock.AvailableQuantity += proc.Quantity;
                if (stock.RowVersion == null || stock.RowVersion.Length == 0) stock.RowVersion = new byte[8];
                await _uow.Repository<BranchStock>().UpdateAsync(stock);
            }

            // Record StockTransaction
            var txn = new StockTransaction
            {
                CompanyId = companyId,
                BranchId = targetBranchId,
                AssetMasterId = assetMaster.Id,
                Quantity = proc.Quantity,
                DeltaQuantity = proc.Quantity,
                Type = TransactionType.Purchase,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Received via {proc.ProcurementNumber} from vendor {proc.Vendor?.VendorName ?? "Unknown"}.",
                UnitCost = proc.UnitPrice,
                UnitPrice = 0,
                CreatedById = proc.ProcuredById
            };
            await _uow.Repository<StockTransaction>().AddAsync(txn);

            // Create individual AssetUnits
            for (int i = 1; i <= proc.Quantity; i++)
            {
                var unit = new AssetUnit
                {
                    CompanyId = companyId,
                    AssetMasterId = assetMaster.Id,
                    SerialNumber = $"{assetMaster.AssetName.Replace(" ", "-")}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}-{i:D3}",
                    BranchId = targetBranchId,
                    Status = "Available",
                    PurchaseType = "FullPurchase",
                    CreatedAt = DateTime.UtcNow
                };
                await _uow.Repository<AssetUnit>().AddAsync(unit);
            }

            // Mark as received
            proc.DeliveryStatus = "Received";
            proc.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AssetProcurement>().UpdateAsync(proc);
            await _uow.CompleteAsync();

            return MapToDto(proc);
        }

        public async Task<bool> DeleteProcurementAsync(int id)
        {
            var list = await _uow.Repository<AssetProcurement>().GetAsync(p => p.Id == id);
            var proc = list.FirstOrDefault();
            if (proc == null) return false;

            proc.IsDeleted = true;
            proc.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AssetProcurement>().UpdateAsync(proc);
            await _uow.CompleteAsync();
            return true;
        }

        private static AssetProcurementDto MapToDto(AssetProcurement p) => new AssetProcurementDto
        {
            Id = p.Id,
            ProcurementNumber = p.ProcurementNumber,
            VendorId = p.VendorId,
            VendorName = p.Vendor?.VendorName ?? string.Empty,
            AssetMasterId = p.AssetMasterId,
            AssetName = p.AssetMaster?.AssetName ?? string.Empty,
            Quantity = p.Quantity,
            UnitPrice = p.UnitPrice,
            TotalAmount = p.TotalAmount,
            PaymentStatus = p.PaymentStatus,
            PaidAmount = p.PaidAmount,
            RemainingAmount = p.RemainingAmount,
            PurchaseDate = p.PurchaseDate,
            InvoiceNumber = p.InvoiceNumber,
            Notes = p.Notes,
            ProcuredByName = p.ProcuredBy?.Username ?? string.Empty,
            DeliveryStatus = p.DeliveryStatus,
            CreatedAt = p.CreatedAt
        };

        public async Task<IEnumerable<ProcurementPaymentHistoryDto>> GetPaymentHistoryAsync(int procurementId)
        {
            var list = await _uow.Repository<ProcurementPaymentHistory>().GetAsync(
                h => h.ProcurementId == procurementId, false, "RecordedBy");
            return list.OrderBy(h => h.CreatedAt).Select(h => new ProcurementPaymentHistoryDto
            {
                Id = h.Id,
                ProcurementId = h.ProcurementId,
                AmountPaid = h.AmountPaid,
                TotalPaidAfter = h.TotalPaidAfter,
                RemainingAfter = h.RemainingAfter,
                PaymentStatus = h.PaymentStatus,
                Notes = h.Notes,
                RecordedByName = h.RecordedBy?.Username ?? string.Empty,
                CreatedAt = h.CreatedAt
            });
        }

        public async Task<AssetProcurementInvoiceDto?> GetInvoiceAsync(int id)
        {
            var items = await _uow.Repository<AssetProcurement>().GetAsync(
                p => p.Id == id, false, "Vendor,AssetMaster,AssetMaster.Category");
            var p = items.FirstOrDefault();
            if (p == null) return null;
            return new AssetProcurementInvoiceDto
            {
                Id = p.Id,
                ProcurementNumber = p.ProcurementNumber,
                InvoiceNumber = p.InvoiceNumber,
                PurchaseDate = p.PurchaseDate,
                VendorName = p.Vendor?.VendorName ?? string.Empty,
                VendorEmail = p.Vendor?.Email,
                VendorPhone = p.Vendor?.Phone,
                VendorAddress = p.Vendor?.Address,
                VendorGST = p.Vendor?.GSTNumber,
                AssetName = p.AssetMaster?.AssetName ?? string.Empty,
                AssetCategory = p.AssetMaster?.Category?.Name,
                Quantity = p.Quantity,
                UnitPrice = p.UnitPrice,
                TotalAmount = p.TotalAmount,
                PaidAmount = p.PaidAmount,
                PaymentStatus = p.PaymentStatus,
                Notes = p.Notes,
            };
        }

        public async Task<IEnumerable<ProcurementPaymentScheduleDto>> GetPaymentSchedulesAsync(int procurementId)
        {
            var list = await _uow.Repository<ProcurementPaymentSchedule>().GetAsync(
                s => s.ProcurementId == procurementId, false, "Procurement,Procurement.AssetMaster");

            // Auto-update overdue status
            var now = DateTime.UtcNow;
            foreach (var s in list.Where(s => s.Status == "Pending" && s.DueDate < now))
            {
                s.Status = "Overdue";
                await _uow.Repository<ProcurementPaymentSchedule>().UpdateAsync(s);
            }
            if (list.Any(s => s.Status == "Overdue"))
                await _uow.CompleteAsync();

            return list.OrderBy(s => s.InstallmentNumber).Select(MapScheduleToDto);
        }

        public async Task<IEnumerable<ProcurementPaymentScheduleDto>> GeneratePaymentScheduleAsync(int procurementId, GeneratePaymentScheduleDto dto)
        {
            var procList = await _uow.Repository<AssetProcurement>().GetAsync(p => p.Id == procurementId, false, "AssetMaster");
            var proc = procList.FirstOrDefault() ?? throw new Exception("Procurement not found");

            var companyId = _tenantService.GetCompanyId() ?? 1;
            var remaining = proc.RemainingAmount;
            var installmentAmount = Math.Round(remaining / dto.NumberOfInstallments, 2);

            // Delete existing pending/overdue schedules
            var existing = await _uow.Repository<ProcurementPaymentSchedule>().GetAsync(
                s => s.ProcurementId == procurementId && s.Status != "Paid");
            foreach (var e in existing)
            {
                e.IsDeleted = true;
                await _uow.Repository<ProcurementPaymentSchedule>().UpdateAsync(e);
            }
            await _uow.CompleteAsync();

            var schedules = new List<ProcurementPaymentSchedule>();
            for (int i = 1; i <= dto.NumberOfInstallments; i++)
            {
                // Last installment gets any rounding remainder
                var amount = (i == dto.NumberOfInstallments)
                    ? remaining - (installmentAmount * (dto.NumberOfInstallments - 1))
                    : installmentAmount;

                var schedule = new ProcurementPaymentSchedule
                {
                    CompanyId = companyId,
                    ProcurementId = procurementId,
                    InstallmentNumber = i,
                    DueDate = dto.FirstDueDate.AddMonths(i - 1),
                    Amount = amount,
                    Status = "Pending",
                    Notes = dto.Notes,
                    CreatedAt = DateTime.UtcNow
                };
                schedules.Add(schedule);
                await _uow.Repository<ProcurementPaymentSchedule>().AddAsync(schedule);
            }
            await _uow.CompleteAsync();

            return schedules.Select(s => new ProcurementPaymentScheduleDto
            {
                Id = s.Id,
                ProcurementId = s.ProcurementId,
                ProcurementNumber = proc.ProcurementNumber,
                AssetName = proc.AssetMaster?.AssetName ?? string.Empty,
                InstallmentNumber = s.InstallmentNumber,
                DueDate = s.DueDate,
                Amount = s.Amount,
                Status = s.Status,
                Notes = s.Notes,
                DaysUntilDue = (int)(s.DueDate - DateTime.UtcNow).TotalDays,
                CreatedAt = s.CreatedAt
            });
        }

        public async Task<ProcurementPaymentScheduleDto?> MarkSchedulePaidAsync(int scheduleId)
        {
            var list = await _uow.Repository<ProcurementPaymentSchedule>().GetAsync(
                s => s.Id == scheduleId, false, "Procurement,Procurement.AssetMaster");
            var schedule = list.FirstOrDefault();
            if (schedule == null) return null;

            schedule.Status = "Paid";
            schedule.PaidDate = DateTime.UtcNow;
            schedule.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<ProcurementPaymentSchedule>().UpdateAsync(schedule);

            // Update procurement payment summary
            var procurement = await _uow.Repository<AssetProcurement>().GetByIdAsync(schedule.ProcurementId);
            if (procurement != null)
            {
                procurement.PaidAmount += schedule.Amount;
                procurement.RemainingAmount = procurement.TotalAmount - procurement.PaidAmount;

                if (procurement.PaidAmount >= procurement.TotalAmount)
                    procurement.PaymentStatus = "FullyPaid";
                else if (procurement.PaidAmount > 0)
                    procurement.PaymentStatus = "PartiallyPaid";

                await _uow.Repository<AssetProcurement>().UpdateAsync(procurement);

                // Record payment history
                var companyId = _tenantService.GetCompanyId() ?? 0;
                var userId = _tenantService.GetUserId();
                await _uow.Repository<ProcurementPaymentHistory>().AddAsync(new ProcurementPaymentHistory
                {
                    CompanyId = companyId,
                    ProcurementId = procurement.Id,
                    AmountPaid = schedule.Amount,
                    TotalPaidAfter = procurement.PaidAmount,
                    RemainingAfter = procurement.RemainingAmount,
                    PaymentStatus = procurement.PaymentStatus,
                    Notes = $"Installment #{schedule.InstallmentNumber} paid",
                    RecordedByUserId = int.TryParse(userId, out var uid) ? uid : 0
                });
            }

            await _uow.CompleteAsync();

            return MapScheduleToDto(schedule);
        }

        public async Task<IEnumerable<ProcurementPaymentScheduleDto>> GetUpcomingPaymentSchedulesAsync(int daysAhead = 30)
        {
            var threshold = DateTime.UtcNow.AddDays(daysAhead);
            var now = DateTime.UtcNow;
            var list = await _uow.Repository<ProcurementPaymentSchedule>().GetAsync(
                s => s.Status != "Paid" && s.DueDate <= threshold,
                false, "Procurement,Procurement.AssetMaster");

            // Mark overdue
            foreach (var s in list.Where(s => s.DueDate < now && s.Status == "Pending"))
            {
                s.Status = "Overdue";
                await _uow.Repository<ProcurementPaymentSchedule>().UpdateAsync(s);
            }
            if (list.Any())
                await _uow.CompleteAsync();

            return list.OrderBy(s => s.DueDate).Select(MapScheduleToDto);
        }

        private static ProcurementPaymentScheduleDto MapScheduleToDto(ProcurementPaymentSchedule s) =>
            new ProcurementPaymentScheduleDto
            {
                Id = s.Id,
                ProcurementId = s.ProcurementId,
                ProcurementNumber = s.Procurement?.ProcurementNumber ?? string.Empty,
                AssetName = s.Procurement?.AssetMaster?.AssetName ?? string.Empty,
                InstallmentNumber = s.InstallmentNumber,
                DueDate = s.DueDate,
                Amount = s.Amount,
                Status = s.Status,
                Notes = s.Notes,
                PaidDate = s.PaidDate,
                DaysUntilDue = (int)(s.DueDate - DateTime.UtcNow).TotalDays,
                CreatedAt = s.CreatedAt
            };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AMCService
    // ─────────────────────────────────────────────────────────────────────────
    public class AMCService : IAMCService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public AMCService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<AMCContractDto>> GetAllAMCContractsAsync(int? assetUnitId = null, string? status = null)
        {
            var list = await _uow.Repository<AMCContract>().GetAsync(
                a => (assetUnitId == null || a.AssetUnitId == assetUnitId) &&
                     (status == null || a.Status == status),
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            return list.OrderByDescending(a => a.AMCStartDate).Select(MapToDto);
        }

        public async Task<AMCContractDto?> GetAMCContractByIdAsync(int id)
        {
            var list = await _uow.Repository<AMCContract>().GetAsync(a => a.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var a = list.FirstOrDefault();
            return a == null ? null : MapToDto(a);
        }

        public async Task<AMCContractDto> CreateAMCContractAsync(CreateAMCContractDto dto, int createdByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var amc = new AMCContract
            {
                CompanyId = companyId,
                AMCNumber = string.IsNullOrWhiteSpace(dto.AMCNumber)
                    ? $"AMC-{DateTime.UtcNow:yyyyMMddHHmmss}"
                    : dto.AMCNumber,
                AssetUnitId = dto.AssetUnitId,
                VendorId = dto.VendorId,
                AMCStartDate = dto.AMCStartDate,
                AMCEndDate = dto.AMCEndDate,
                AMCAmount = dto.AMCAmount,
                BillingCycle = string.IsNullOrWhiteSpace(dto.BillingCycle) ? "Yearly" : dto.BillingCycle,
                ContractDocument = dto.ContractDocument,
                Status = "Active",
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdByUserId.ToString()
            };
            await _uow.Repository<AMCContract>().AddAsync(amc);
            await _uow.CompleteAsync();

            // Auto-generate payment schedule
            await GenerateAmcScheduleInternal(amc, companyId);

            return MapToDto(amc);
        }

        public async Task<AMCContractDto?> UpdateAMCContractAsync(int id, CreateAMCContractDto dto)
        {
            var list = await _uow.Repository<AMCContract>().GetAsync(a => a.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var amc = list.FirstOrDefault();
            if (amc == null) return null;

            amc.AssetUnitId = dto.AssetUnitId;
            amc.VendorId = dto.VendorId;
            amc.AMCStartDate = dto.AMCStartDate;
            amc.AMCEndDate = dto.AMCEndDate;
            amc.AMCAmount = dto.AMCAmount;
            amc.BillingCycle = string.IsNullOrWhiteSpace(dto.BillingCycle) ? amc.BillingCycle : dto.BillingCycle;
            amc.ContractDocument = dto.ContractDocument;
            amc.Notes = dto.Notes;
            amc.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<AMCContract>().UpdateAsync(amc);
            await _uow.CompleteAsync();
            return MapToDto(amc);
        }

        public async Task<bool> DeleteAMCContractAsync(int id)
        {
            var list = await _uow.Repository<AMCContract>().GetAsync(a => a.Id == id);
            var amc = list.FirstOrDefault();
            if (amc == null) return false;

            amc.IsDeleted = true;
            amc.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AMCContract>().UpdateAsync(amc);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<AMCContractDto>> GetExpiringAMCContractsAsync(int daysAhead = 30)
        {
            var threshold = DateTime.UtcNow.AddDays(daysAhead + 1); // +1 to include end-of-day on cutoff date
            var list = await _uow.Repository<AMCContract>().GetAsync(
                a => a.Status == "Active" && a.AMCEndDate < threshold,
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            return list.OrderBy(a => a.AMCEndDate).Select(MapToDto);
        }

        public async Task<IEnumerable<AmcPaymentScheduleDto>> GetAmcPaymentSchedulesAsync(int amcContractId)
        {
            var schedules = await _uow.Repository<AmcPaymentSchedule>()
                .GetAsync(s => s.AMCContractId == amcContractId, false, "AMCContract,AMCContract.AssetUnit,AMCContract.AssetUnit.AssetMaster,AMCContract.Vendor");
            return schedules.OrderBy(s => s.InstallmentNumber).Select(MapScheduleToDto);
        }

        public async Task<IEnumerable<AmcPaymentScheduleDto>> GenerateAmcPaymentScheduleAsync(int amcContractId)
        {
            var contractList = await _uow.Repository<AMCContract>().GetAsync(
                a => a.Id == amcContractId, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var amc = contractList.FirstOrDefault() ?? throw new InvalidOperationException("AMC contract not found.");

            var companyId = _tenantService.GetCompanyId() ?? 1;

            // Delete existing pending schedules
            var existing = await _uow.Repository<AmcPaymentSchedule>().GetAsync(s => s.AMCContractId == amcContractId && s.Status == "Pending");
            foreach (var s in existing)
            {
                s.IsDeleted = true;
                await _uow.Repository<AmcPaymentSchedule>().UpdateAsync(s);
            }

            await GenerateAmcScheduleInternal(amc, companyId);
            return await GetAmcPaymentSchedulesAsync(amcContractId);
        }

        private async Task GenerateAmcScheduleInternal(AMCContract amc, int companyId)
        {
            var intervalDays = amc.BillingCycle switch
            {
                "Monthly"    => 30,
                "Quarterly"  => 90,
                "HalfYearly" => 180,
                "Yearly"     => 365,
                _            => 365
            };

            var totalDays = (amc.AMCEndDate.Date - amc.AMCStartDate.Date).TotalDays;
            var count = Math.Max(1, (int)Math.Round(totalDays / intervalDays));
            var installmentAmount = Math.Round(amc.AMCAmount / count, 2);

            for (int i = 1; i <= count; i++)
            {
                var dueDate = amc.AMCStartDate.AddDays(intervalDays * (i - 1));
                if (dueDate > amc.AMCEndDate) break;
                await _uow.Repository<AmcPaymentSchedule>().AddAsync(new AmcPaymentSchedule
                {
                    CompanyId = companyId,
                    AMCContractId = amc.Id,
                    InstallmentNumber = i,
                    DueDate = dueDate,
                    Amount = installmentAmount,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _uow.CompleteAsync();
        }

        public async Task<AmcPaymentScheduleDto?> MarkAmcPaymentPaidAsync(int scheduleId)
        {
            var list = await _uow.Repository<AmcPaymentSchedule>()
                .GetAsync(s => s.Id == scheduleId, false, "AMCContract,AMCContract.AssetUnit,AMCContract.AssetUnit.AssetMaster,AMCContract.Vendor");
            var schedule = list.FirstOrDefault();
            if (schedule == null) return null;

            schedule.Status = "Paid";
            schedule.PaidDate = DateTime.UtcNow;
            schedule.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AmcPaymentSchedule>().UpdateAsync(schedule);
            await _uow.CompleteAsync();
            return MapScheduleToDto(schedule);
        }

        public async Task<IEnumerable<AmcPaymentScheduleDto>> GetUpcomingAmcPaymentsAsync(int daysAhead = 30)
        {
            var today = DateTime.UtcNow.Date;
            var cutoff = today.AddDays(daysAhead + 1); // +1 to include end-of-day on cutoff date
            var schedules = await _uow.Repository<AmcPaymentSchedule>()
                .GetAsync(s => s.Status == "Pending" && s.DueDate < cutoff,
                    false, "AMCContract,AMCContract.AssetUnit,AMCContract.AssetUnit.AssetMaster,AMCContract.Vendor");
            return schedules.OrderBy(s => s.DueDate).Select(s =>
            {
                var dto = MapScheduleToDto(s);
                if (s.DueDate < today) dto.Status = "Overdue";
                return dto;
            });
        }

        public async Task<IEnumerable<AmcPaymentScheduleDto>> GetAmcPaymentHistoryAsync(int? vendorId = null, int? assetUnitId = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var schedules = await _uow.Repository<AmcPaymentSchedule>()
                .GetAsync(s =>
                    (vendorId == null || s.AMCContract.VendorId == vendorId) &&
                    (assetUnitId == null || s.AMCContract.AssetUnitId == assetUnitId) &&
                    (status == null || s.Status == status) &&
                    (fromDate == null || s.DueDate >= fromDate.Value.Date) &&
                    (toDate == null || s.DueDate < toDate.Value.Date.AddDays(1)),
                    false, "AMCContract,AMCContract.AssetUnit,AMCContract.AssetUnit.AssetMaster,AMCContract.Vendor");
            return schedules.OrderByDescending(s => s.DueDate).Select(MapScheduleToDto);
        }

        private static AmcPaymentScheduleDto MapScheduleToDto(AmcPaymentSchedule s) => new AmcPaymentScheduleDto
        {
            Id = s.Id,
            AMCContractId = s.AMCContractId,
            AMCNumber = s.AMCContract?.AMCNumber ?? "",
            AssetName = s.AMCContract?.AssetUnit?.AssetMaster?.AssetName ?? "",
            SerialNumber = s.AMCContract?.AssetUnit?.SerialNumber ?? "",
            VendorName = s.AMCContract?.Vendor?.VendorName ?? "",
            InstallmentNumber = s.InstallmentNumber,
            DueDate = s.DueDate,
            Amount = s.Amount,
            Status = s.Status,
            PaidDate = s.PaidDate,
            Notes = s.Notes,
            CreatedAt = s.CreatedAt
        };

        private static AMCContractDto MapToDto(AMCContract a) => new AMCContractDto
        {
            Id = a.Id,
            AMCNumber = a.AMCNumber,
            AssetUnitId = a.AssetUnitId,
            SerialNumber = a.AssetUnit?.SerialNumber ?? string.Empty,
            AssetName = a.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
            VendorId = a.VendorId,
            VendorName = a.Vendor?.VendorName ?? string.Empty,
            AMCStartDate = a.AMCStartDate,
            AMCEndDate = a.AMCEndDate,
            AMCAmount = a.AMCAmount,
            BillingCycle = a.BillingCycle,
            ContractDocument = a.ContractDocument,
            Status = a.Status,
            Notes = a.Notes,
            DaysUntilExpiry = Math.Max(0, (int)(a.AMCEndDate.Date - DateTime.UtcNow.Date).TotalDays),
            CreatedAt = a.CreatedAt
        };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // MaintenanceService
    // ─────────────────────────────────────────────────────────────────────────
    public class MaintenanceService : IMaintenanceService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public MaintenanceService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetAllSchedulesAsync(int? assetUnitId = null, string? status = null)
        {
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(
                s => (assetUnitId == null || s.AssetUnitId == assetUnitId) &&
                     (status == null || s.Status == status),
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");

            var today = DateTime.UtcNow.Date;
            return list.OrderBy(s => s.NextServiceDate).Select(s => MapScheduleToDto(s, today));
        }

        public async Task<PreventiveMaintenanceScheduleDto?> GetScheduleByIdAsync(int id)
        {
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(s => s.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var s = list.FirstOrDefault();
            return s == null ? null : MapScheduleToDto(s, DateTime.UtcNow.Date);
        }

        public async Task<PreventiveMaintenanceScheduleDto> CreateScheduleAsync(CreatePMScheduleDto dto, int createdByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");

            // Auto-compute NextServiceDate from LastServiceDate + frequency if not provided
            var nextServiceDate = dto.NextServiceDate.HasValue && dto.NextServiceDate.Value != default
                ? dto.NextServiceDate.Value
                : dto.LastServiceDate.HasValue
                    ? CalculateNextDate(dto.LastServiceDate.Value, dto.MaintenanceFrequency, dto.CustomIntervalDays)
                    : DateTime.UtcNow.Date;

            var schedule = new PreventiveMaintenanceSchedule
            {
                CompanyId = companyId,
                AssetUnitId = dto.AssetUnitId,
                MaintenanceFrequency = dto.MaintenanceFrequency,
                CustomIntervalDays = dto.CustomIntervalDays,
                LastServiceDate = dto.LastServiceDate,
                NextServiceDate = nextServiceDate,
                VendorId = dto.VendorId,
                AssignedTechnician = dto.AssignedTechnician,
                ServiceCost = dto.ServiceCost,
                Notes = dto.Notes,
                Status = ComputeStatus(nextServiceDate, DateTime.UtcNow.Date),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdByUserId.ToString()
            };
            await _uow.Repository<PreventiveMaintenanceSchedule>().AddAsync(schedule);
            await _uow.CompleteAsync();
            return MapScheduleToDto(schedule, DateTime.UtcNow.Date);
        }

        public async Task<PreventiveMaintenanceScheduleDto?> UpdateScheduleAsync(int id, CreatePMScheduleDto dto)
        {
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(s => s.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var schedule = list.FirstOrDefault();
            if (schedule == null) return null;

            var updatedNextServiceDate = dto.NextServiceDate.HasValue && dto.NextServiceDate.Value != default
                ? dto.NextServiceDate.Value
                : dto.LastServiceDate.HasValue
                    ? CalculateNextDate(dto.LastServiceDate.Value, dto.MaintenanceFrequency, dto.CustomIntervalDays)
                    : schedule.NextServiceDate;

            schedule.AssetUnitId = dto.AssetUnitId;
            schedule.MaintenanceFrequency = dto.MaintenanceFrequency;
            schedule.CustomIntervalDays = dto.CustomIntervalDays;
            schedule.LastServiceDate = dto.LastServiceDate;
            schedule.NextServiceDate = updatedNextServiceDate;
            schedule.VendorId = dto.VendorId;
            schedule.AssignedTechnician = dto.AssignedTechnician;
            schedule.ServiceCost = dto.ServiceCost;
            schedule.Notes = dto.Notes;
            schedule.Status = ComputeStatus(updatedNextServiceDate, DateTime.UtcNow.Date);
            schedule.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<PreventiveMaintenanceSchedule>().UpdateAsync(schedule);
            await _uow.CompleteAsync();
            return MapScheduleToDto(schedule, DateTime.UtcNow.Date);
        }

        public async Task<bool> DeleteScheduleAsync(int id)
        {
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(s => s.Id == id);
            var schedule = list.FirstOrDefault();
            if (schedule == null) return false;

            schedule.IsDeleted = true;
            schedule.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<PreventiveMaintenanceSchedule>().UpdateAsync(schedule);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<MaintenanceHistoryDto> CompleteMaintenanceAsync(int scheduleId, CompleteMaintenanceDto dto, int recordedByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");

            var schedList = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(
                s => s.Id == scheduleId, false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            var schedule = schedList.FirstOrDefault()
                ?? throw new KeyNotFoundException($"Schedule {scheduleId} not found");

            // Create history record
            var history = new MaintenanceHistory
            {
                CompanyId = companyId,
                AssetUnitId = schedule.AssetUnitId,
                ServiceDate = dto.ServiceDate,
                VendorId = dto.VendorId,
                TechnicianName = dto.TechnicianName,
                ServiceType = dto.ServiceType,
                Cost = dto.Cost,
                Remarks = dto.Remarks,
                ScheduleId = scheduleId,
                RecordedById = recordedByUserId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = recordedByUserId.ToString()
            };
            await _uow.Repository<MaintenanceHistory>().AddAsync(history);

            // Recalculate next service date
            schedule.LastServiceDate = dto.ServiceDate;
            schedule.NextServiceDate = CalculateNextDate(dto.ServiceDate, schedule.MaintenanceFrequency, schedule.CustomIntervalDays);
            schedule.Status = ComputeStatus(schedule.NextServiceDate, DateTime.UtcNow.Date);
            schedule.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<PreventiveMaintenanceSchedule>().UpdateAsync(schedule);

            await _uow.CompleteAsync();

            return new MaintenanceHistoryDto
            {
                Id = history.Id,
                AssetUnitId = history.AssetUnitId,
                SerialNumber = schedule.AssetUnit?.SerialNumber ?? string.Empty,
                AssetName = schedule.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                ServiceDate = history.ServiceDate,
                VendorId = history.VendorId,
                TechnicianName = history.TechnicianName,
                ServiceType = history.ServiceType,
                Cost = history.Cost,
                Remarks = history.Remarks,
                ScheduleId = history.ScheduleId,
                RecordedByName = recordedByUserId.ToString(),
                CreatedAt = history.CreatedAt
            };
        }

        public async Task<IEnumerable<MaintenanceHistoryDto>> GetMaintenanceHistoryAsync(int? assetUnitId = null)
        {
            var list = await _uow.Repository<MaintenanceHistory>().GetAsync(
                h => assetUnitId == null || h.AssetUnitId == assetUnitId,
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor,RecordedBy");
            return list.OrderByDescending(h => h.ServiceDate).Select(MapHistoryToDto);
        }

        public async Task<MaintenanceHistoryDto?> GetMaintenanceHistoryByIdAsync(int id)
        {
            var list = await _uow.Repository<MaintenanceHistory>().GetAsync(
                h => h.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,Vendor,RecordedBy");
            var h = list.FirstOrDefault();
            return h == null ? null : MapHistoryToDto(h);
        }

        public async Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetOverdueSchedulesAsync()
        {
            var today = DateTime.UtcNow.Date;
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(
                s => s.NextServiceDate < today && s.Status != "Completed",
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            return list.OrderBy(s => s.NextServiceDate).Select(s => MapScheduleToDto(s, today));
        }

        public async Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetUpcomingSchedulesAsync(int daysAhead = 15)
        {
            var today = DateTime.UtcNow.Date;
            var threshold = today.AddDays(daysAhead + 1);
            var list = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(
                s => s.NextServiceDate >= today && s.NextServiceDate < threshold,
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");
            return list.OrderBy(s => s.NextServiceDate).Select(s => MapScheduleToDto(s, today));
        }

        public async Task<IEnumerable<MaintenanceDashboardAlertDto>> GetDashboardAlertsAsync()
        {
            var today = DateTime.UtcNow.Date;
            var threshold = today.AddDays(16); // +1 to include day 15
            var alerts = new List<MaintenanceDashboardAlertDto>();

            // Maintenance schedule alerts
            var schedules = await _uow.Repository<PreventiveMaintenanceSchedule>().GetAsync(
                s => s.NextServiceDate < threshold,
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");

            foreach (var s in schedules)
            {
                var daysRemaining = (int)(s.NextServiceDate.Date - today).TotalDays;
                var alertType = daysRemaining < 0 ? "Overdue"
                    : daysRemaining == 0 ? "DueToday"
                    : "DueSoon";

                alerts.Add(new MaintenanceDashboardAlertDto
                {
                    AssetUnitId = s.AssetUnitId,
                    SerialNumber = s.AssetUnit?.SerialNumber ?? string.Empty,
                    AssetName = s.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                    AlertType = alertType,
                    DueDate = s.NextServiceDate,
                    DaysOverdueOrRemaining = Math.Abs(daysRemaining),
                    VendorName = s.Vendor?.VendorName,
                    ScheduleId = s.Id
                });
            }

            // AMC expiry alerts (within 30 days)
            var amcThreshold = today.AddDays(31); // +1 to include day 30
            var amcs = await _uow.Repository<AMCContract>().GetAsync(
                a => a.Status == "Active" && a.AMCEndDate < amcThreshold,
                false, "AssetUnit,AssetUnit.AssetMaster,Vendor");

            foreach (var a in amcs)
            {
                alerts.Add(new MaintenanceDashboardAlertDto
                {
                    AssetUnitId = a.AssetUnitId,
                    SerialNumber = a.AssetUnit?.SerialNumber ?? string.Empty,
                    AssetName = a.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                    AlertType = "AMCExpiring",
                    DueDate = a.AMCEndDate,
                    DaysOverdueOrRemaining = Math.Max(0, (int)(a.AMCEndDate.Date - today).TotalDays),
                    VendorName = a.Vendor?.VendorName,
                    AMCContractId = a.Id
                });
            }

            return alerts.OrderBy(a => a.DueDate);
        }

        private static DateTime CalculateNextDate(DateTime fromDate, string frequency, int? customDays)
        {
            return frequency switch
            {
                "Monthly" => fromDate.AddMonths(1),
                "Every2Months" => fromDate.AddMonths(2),
                "Every3Months" => fromDate.AddMonths(3),
                "Every6Months" => fromDate.AddMonths(6),
                "Yearly" => fromDate.AddMonths(12),
                "Custom" => fromDate.AddDays(customDays ?? 30),
                _ => fromDate.AddMonths(1)
            };
        }

        private static string ComputeStatus(DateTime nextDate, DateTime today)
        {
            var diff = (nextDate.Date - today).TotalDays;
            if (diff < 0) return "Overdue";
            if (diff == 0) return "Due";
            if (diff <= 15) return "Upcoming";
            return "Upcoming";
        }

        public async Task<IEnumerable<MaintenanceBillingScheduleDto>> GetBillingSchedulesAsync(int maintenanceScheduleId)
        {
            var list = await _uow.Repository<MaintenanceBillingSchedule>()
                .GetAsync(b => b.MaintenanceScheduleId == maintenanceScheduleId, false, "MaintenanceSchedule,MaintenanceSchedule.AssetUnit,MaintenanceSchedule.AssetUnit.AssetMaster");
            return list.OrderBy(b => b.InstallmentNumber).Select(MapBillingToDto);
        }

        public async Task<IEnumerable<MaintenanceBillingScheduleDto>> GenerateBillingScheduleAsync(int maintenanceScheduleId, GenerateMaintenanceBillingDto dto)
        {
            var schedList = await _uow.Repository<PreventiveMaintenanceSchedule>()
                .GetAsync(s => s.Id == maintenanceScheduleId, false, "AssetUnit,AssetUnit.AssetMaster");
            var schedule = schedList.FirstOrDefault() ?? throw new InvalidOperationException("Maintenance schedule not found.");

            // Delete existing billing schedules
            var existing = await _uow.Repository<MaintenanceBillingSchedule>()
                .GetAsync(b => b.MaintenanceScheduleId == maintenanceScheduleId);
            foreach (var b in existing)
            {
                b.IsDeleted = true;
                await _uow.Repository<MaintenanceBillingSchedule>().UpdateAsync(b);
            }

            var companyId = _tenantService.GetCompanyId() ?? 1;
            var intervalDays = schedule.MaintenanceFrequency switch
            {
                "Monthly" => 30,
                "Every2Months" => 60,
                "Every3Months" => 90,
                "Every6Months" => 180,
                "Yearly" => 365,
                "Custom" => schedule.CustomIntervalDays ?? 30,
                _ => 30
            };

            var installmentAmount = dto.NumberOfInstallments > 0
                ? Math.Round(schedule.ServiceCost / dto.NumberOfInstallments, 2)
                : schedule.ServiceCost;

            // Use NextServiceDate if valid; otherwise fall back to today
            var startDate = schedule.NextServiceDate > new DateTime(2000, 1, 1)
                ? schedule.NextServiceDate.Date
                : DateTime.UtcNow.Date;

            var billings = new List<MaintenanceBillingSchedule>();
            for (int i = 1; i <= dto.NumberOfInstallments; i++)
            {
                billings.Add(new MaintenanceBillingSchedule
                {
                    CompanyId = companyId,
                    MaintenanceScheduleId = maintenanceScheduleId,
                    InstallmentNumber = i,
                    DueDate = startDate.AddDays(intervalDays * (i - 1)),
                    Amount = installmentAmount,
                    Status = "Pending",
                    CreatedAt = DateTime.UtcNow
                });
            }

            foreach (var b in billings)
                await _uow.Repository<MaintenanceBillingSchedule>().AddAsync(b);
            await _uow.CompleteAsync();

            return billings.Select(b => new MaintenanceBillingScheduleDto
            {
                Id = b.Id,
                MaintenanceScheduleId = b.MaintenanceScheduleId,
                AssetName = schedule.AssetUnit?.AssetMaster?.AssetName ?? "",
                SerialNumber = schedule.AssetUnit?.SerialNumber ?? "",
                InstallmentNumber = b.InstallmentNumber,
                DueDate = b.DueDate,
                Amount = b.Amount,
                Status = b.Status,
                PaidDate = b.PaidDate,
                Notes = b.Notes,
                CreatedAt = b.CreatedAt
            });
        }

        public async Task<MaintenanceBillingScheduleDto?> MarkBillingPaidAsync(int billingId)
        {
            var list = await _uow.Repository<MaintenanceBillingSchedule>()
                .GetAsync(b => b.Id == billingId, false, "MaintenanceSchedule,MaintenanceSchedule.AssetUnit,MaintenanceSchedule.AssetUnit.AssetMaster");
            var billing = list.FirstOrDefault();
            if (billing == null) return null;

            billing.Status = "Paid";
            billing.PaidDate = DateTime.UtcNow;
            billing.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<MaintenanceBillingSchedule>().UpdateAsync(billing);
            await _uow.CompleteAsync();
            return MapBillingToDto(billing);
        }

        public async Task<IEnumerable<MaintenanceBillingScheduleDto>> GetUpcomingBillingsAsync(int daysAhead = 30)
        {
            var today = DateTime.UtcNow.Date;
            var cutoff = today.AddDays(daysAhead + 1); // +1 to include end-of-day on cutoff date
            var list = await _uow.Repository<MaintenanceBillingSchedule>()
                .GetAsync(b => b.Status == "Pending" && b.DueDate < cutoff,
                    false, "MaintenanceSchedule,MaintenanceSchedule.AssetUnit,MaintenanceSchedule.AssetUnit.AssetMaster");
            return list.OrderBy(b => b.DueDate).Select(b =>
            {
                var dto = MapBillingToDto(b);
                if (b.DueDate < today) dto.Status = "Overdue";
                return dto;
            });
        }

        public async Task<MaintenanceReportDto> GetMaintenanceReportAsync(int month, int year)
        {
            var today = DateTime.UtcNow.Date;

            // Serviced this month: history records in the given month/year
            var fromDate = new DateTime(year, month, 1);
            var toDate = fromDate.AddMonths(1);
            var history = await _uow.Repository<MaintenanceHistory>()
                .GetAsync(h => h.ServiceDate >= fromDate && h.ServiceDate < toDate,
                    false, "AssetUnit,AssetUnit.AssetMaster");

            // Upcoming schedules: NextServiceDate >= today, not completed
            var upcoming = await _uow.Repository<PreventiveMaintenanceSchedule>()
                .GetAsync(s => s.NextServiceDate >= today && s.Status != "Completed",
                    false, "AssetUnit,AssetUnit.AssetMaster");

            // Overdue tasks: NextServiceDate < today, not completed
            var overdue = await _uow.Repository<PreventiveMaintenanceSchedule>()
                .GetAsync(s => s.NextServiceDate < today && s.Status != "Completed",
                    false, "AssetUnit,AssetUnit.AssetMaster");

            var servicedItems = history.Select(h => new MaintenanceReportServicedItem
            {
                AssetName = h.AssetUnit?.AssetMaster?.AssetName ?? "",
                AssetCode = h.AssetUnit?.SerialNumber ?? "",
                ServiceDate = h.ServiceDate,
                ServiceType = h.ServiceType ?? "Preventive",
                TechnicianName = h.TechnicianName,
                Cost = h.Cost
            }).ToList();

            var upcomingItems = upcoming.OrderBy(s => s.NextServiceDate).Select(s => new MaintenanceReportScheduleItem
            {
                AssetName = s.AssetUnit?.AssetMaster?.AssetName ?? "",
                AssetCode = s.AssetUnit?.SerialNumber ?? "",
                MaintenanceFrequency = s.MaintenanceFrequency,
                NextServiceDate = s.NextServiceDate,
                AssignedTechnician = s.AssignedTechnician,
                DaysOverdue = 0
            }).ToList();

            var overdueItems = overdue.OrderBy(s => s.NextServiceDate).Select(s => new MaintenanceReportScheduleItem
            {
                AssetName = s.AssetUnit?.AssetMaster?.AssetName ?? "",
                AssetCode = s.AssetUnit?.SerialNumber ?? "",
                MaintenanceFrequency = s.MaintenanceFrequency,
                NextServiceDate = s.NextServiceDate,
                AssignedTechnician = s.AssignedTechnician,
                DaysOverdue = (int)(today - s.NextServiceDate.Date).TotalDays
            }).ToList();

            var costPerAsset = history
                .GroupBy(h => new { h.AssetUnitId, AssetName = h.AssetUnit?.AssetMaster?.AssetName ?? "", AssetCode = h.AssetUnit?.SerialNumber ?? "" })
                .Select(g => new MaintenanceReportCostItem
                {
                    AssetName = g.Key.AssetName,
                    AssetCode = g.Key.AssetCode,
                    TotalCost = g.Sum(h => h.Cost),
                    ServicesCount = g.Count(),
                    AvgCost = g.Count() > 0 ? Math.Round(g.Sum(h => h.Cost) / g.Count(), 2) : 0
                }).ToList();

            return new MaintenanceReportDto
            {
                ServicedThisMonth = servicedItems,
                UpcomingSchedule = upcomingItems,
                OverdueTasks = overdueItems,
                CostPerAsset = costPerAsset,
                TotalCost = servicedItems.Sum(s => s.Cost)
            };
        }

        private static MaintenanceBillingScheduleDto MapBillingToDto(MaintenanceBillingSchedule b) =>
            new MaintenanceBillingScheduleDto
            {
                Id = b.Id,
                MaintenanceScheduleId = b.MaintenanceScheduleId,
                AssetName = b.MaintenanceSchedule?.AssetUnit?.AssetMaster?.AssetName ?? "",
                SerialNumber = b.MaintenanceSchedule?.AssetUnit?.SerialNumber ?? "",
                InstallmentNumber = b.InstallmentNumber,
                DueDate = b.DueDate,
                Amount = b.Amount,
                Status = b.Status,
                PaidDate = b.PaidDate,
                Notes = b.Notes,
                CreatedAt = b.CreatedAt
            };

        private static PreventiveMaintenanceScheduleDto MapScheduleToDto(PreventiveMaintenanceSchedule s, DateTime today) =>
            new PreventiveMaintenanceScheduleDto
            {
                Id = s.Id,
                AssetUnitId = s.AssetUnitId,
                SerialNumber = s.AssetUnit?.SerialNumber ?? string.Empty,
                AssetName = s.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                MaintenanceFrequency = s.MaintenanceFrequency,
                CustomIntervalDays = s.CustomIntervalDays,
                LastServiceDate = s.LastServiceDate,
                NextServiceDate = s.NextServiceDate,
                VendorId = s.VendorId,
                VendorName = s.Vendor?.VendorName,
                AssignedTechnician = s.AssignedTechnician,
                Status = s.Status,
                ServiceCost = s.ServiceCost,
                Notes = s.Notes,
                DaysUntilDue = (int)(s.NextServiceDate.Date - today).TotalDays,
                CreatedAt = s.CreatedAt
            };

        private static MaintenanceHistoryDto MapHistoryToDto(MaintenanceHistory h) =>
            new MaintenanceHistoryDto
            {
                Id = h.Id,
                AssetUnitId = h.AssetUnitId,
                SerialNumber = h.AssetUnit?.SerialNumber ?? string.Empty,
                AssetName = h.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                ServiceDate = h.ServiceDate,
                VendorId = h.VendorId,
                VendorName = h.Vendor?.VendorName,
                TechnicianName = h.TechnicianName,
                ServiceType = h.ServiceType,
                Cost = h.Cost,
                Remarks = h.Remarks,
                ScheduleId = h.ScheduleId,
                RecordedByName = h.RecordedBy?.Username ?? string.Empty,
                CreatedAt = h.CreatedAt
            };
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DepreciationService
    // ─────────────────────────────────────────────────────────────────────────
    public class DepreciationService : IDepreciationService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public DepreciationService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<AssetDepreciationDto>> GetAllDepreciationsAsync(int? assetUnitId = null)
        {
            var list = await _uow.Repository<AssetDepreciation>().GetAsync(
                d => assetUnitId == null || d.AssetUnitId == assetUnitId,
                false, "AssetUnit,AssetUnit.AssetMaster");
            return list.OrderByDescending(d => d.LastCalculatedDate).Select(MapToDto);
        }

        public async Task<AssetDepreciationDto?> GetDepreciationByIdAsync(int id)
        {
            var list = await _uow.Repository<AssetDepreciation>().GetAsync(d => d.Id == id, false, "AssetUnit,AssetUnit.AssetMaster");
            var d = list.FirstOrDefault();
            return d == null ? null : MapToDto(d);
        }

        public async Task<AssetDepreciationDto> CreateDepreciationAsync(CreateDepreciationDto dto, int createdByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var dep = new AssetDepreciation
            {
                CompanyId = companyId,
                AssetUnitId = dto.AssetUnitId,
                PurchaseValue = dto.PurchaseValue,
                ResidualValue = dto.ResidualValue,
                UsefulLifeYears = dto.UsefulLifeYears,
                DepreciationMethod = dto.DepreciationMethod,
                CurrentBookValue = dto.PurchaseValue,
                LastCalculatedDate = DateTime.UtcNow,
                DepreciationRate = dto.DepreciationRate,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = createdByUserId.ToString()
            };
            await _uow.Repository<AssetDepreciation>().AddAsync(dep);
            await _uow.CompleteAsync();
            return MapToDto(dep);
        }

        public async Task<AssetDepreciationDto?> UpdateDepreciationAsync(int id, CreateDepreciationDto dto)
        {
            var list = await _uow.Repository<AssetDepreciation>().GetAsync(d => d.Id == id, false, "AssetUnit,AssetUnit.AssetMaster");
            var dep = list.FirstOrDefault();
            if (dep == null) return null;

            dep.AssetUnitId = dto.AssetUnitId;
            dep.PurchaseValue = dto.PurchaseValue;
            dep.ResidualValue = dto.ResidualValue;
            dep.UsefulLifeYears = dto.UsefulLifeYears;
            dep.DepreciationMethod = dto.DepreciationMethod;
            dep.DepreciationRate = dto.DepreciationRate;
            dep.Notes = dto.Notes;
            dep.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<AssetDepreciation>().UpdateAsync(dep);
            await _uow.CompleteAsync();

            return await GetDepreciationByIdAsync(id);
        }

        public async Task<AssetDepreciationDto?> RecalculateDepreciationAsync(int id)
        {
            // Load without navigation properties to avoid tracking conflicts on save
            var depList = await _uow.Repository<AssetDepreciation>().GetAsync(d => d.Id == id);
            var dep = depList.FirstOrDefault();
            if (dep == null) return null;

            decimal annualDepreciation;
            if (dep.DepreciationMethod == "StraightLine")
            {
                annualDepreciation = dep.UsefulLifeYears > 0
                    ? (dep.PurchaseValue - dep.ResidualValue) / dep.UsefulLifeYears
                    : 0;
            }
            else // DecliningBalance
            {
                annualDepreciation = dep.CurrentBookValue * (dep.DepreciationRate / 100m);
            }

            dep.CurrentBookValue = Math.Max(dep.ResidualValue, dep.CurrentBookValue - annualDepreciation);
            dep.LastCalculatedDate = DateTime.UtcNow;
            dep.LastModifiedAt = DateTime.UtcNow;

            // Entity is already tracked; save directly without re-setting state
            await _uow.CompleteAsync();

            // Reload with navigation properties for the response DTO
            return await GetDepreciationByIdAsync(id);
        }

        public async Task<bool> DeleteDepreciationAsync(int id)
        {
            var list = await _uow.Repository<AssetDepreciation>().GetAsync(d => d.Id == id);
            var dep = list.FirstOrDefault();
            if (dep == null) return false;

            dep.IsDeleted = true;
            dep.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AssetDepreciation>().UpdateAsync(dep);
            await _uow.CompleteAsync();
            return true;
        }

        private static AssetDepreciationDto MapToDto(AssetDepreciation d)
        {
            decimal annual;
            if (d.DepreciationMethod == "StraightLine")
                annual = d.UsefulLifeYears > 0 ? (d.PurchaseValue - d.ResidualValue) / d.UsefulLifeYears : 0;
            else
                annual = d.CurrentBookValue * (d.DepreciationRate / 100m);

            return new AssetDepreciationDto
            {
                Id = d.Id,
                AssetUnitId = d.AssetUnitId,
                SerialNumber = d.AssetUnit?.SerialNumber ?? string.Empty,
                AssetName = d.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                PurchaseValue = d.PurchaseValue,
                ResidualValue = d.ResidualValue,
                UsefulLifeYears = d.UsefulLifeYears,
                DepreciationMethod = d.DepreciationMethod,
                CurrentBookValue = d.CurrentBookValue,
                LastCalculatedDate = d.LastCalculatedDate,
                DepreciationRate = d.DepreciationRate,
                Notes = d.Notes,
                AnnualDepreciation = annual,
                CreatedAt = d.CreatedAt
            };
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AuditService
    // ─────────────────────────────────────────────────────────────────────────
    public class AuditRecordService : IAuditService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;

        public AuditRecordService(IUnitOfWork uow, ITenantService tenantService)
        {
            _uow = uow;
            _tenantService = tenantService;
        }

        public async Task<IEnumerable<AssetAuditRecordDto>> GetAuditHistoryAsync(int? assetUnitId = null)
        {
            var list = await _uow.Repository<AssetAuditRecord>().GetAsync(
                r => assetUnitId == null || r.AssetUnitId == assetUnitId,
                false, "AssetUnit,AssetUnit.AssetMaster,AuditedBy");
            return list.OrderByDescending(r => r.AuditDate).Select(MapToDto);
        }

        public async Task<AssetAuditRecordDto?> GetAuditRecordByIdAsync(int id)
        {
            var list = await _uow.Repository<AssetAuditRecord>().GetAsync(r => r.Id == id, false, "AssetUnit,AssetUnit.AssetMaster,AuditedBy");
            var r = list.FirstOrDefault();
            return r == null ? null : MapToDto(r);
        }

        public async Task<AssetAuditRecordDto> CreateAuditRecordAsync(CreateAuditRecordDto dto, int auditedByUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company context required");
            var record = new AssetAuditRecord
            {
                CompanyId = companyId,
                AssetUnitId = dto.AssetUnitId,
                AuditDate = dto.AuditDate,
                VerifiedBy = dto.VerifiedBy,
                ConditionStatus = dto.ConditionStatus,
                Remarks = dto.Remarks,
                AuditedById = auditedByUserId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = auditedByUserId.ToString()
            };
            await _uow.Repository<AssetAuditRecord>().AddAsync(record);
            await _uow.CompleteAsync();
            return MapToDto(record);
        }

        public async Task<AssetAuditRecordDto?> UpdateAuditRecordAsync(int id, CreateAuditRecordDto dto)
        {
            var list = await _uow.Repository<AssetAuditRecord>().GetAsync(r => r.Id == id, false, "AssetUnit,AssetUnit.AssetMaster");
            var record = list.FirstOrDefault();
            if (record == null) return null;

            record.AssetUnitId = dto.AssetUnitId;
            record.AuditDate = dto.AuditDate;
            record.VerifiedBy = dto.VerifiedBy;
            record.ConditionStatus = dto.ConditionStatus;
            record.Remarks = dto.Remarks;
            record.LastModifiedAt = DateTime.UtcNow;

            await _uow.Repository<AssetAuditRecord>().UpdateAsync(record);
            await _uow.CompleteAsync();

            // Re-fetch with includes for proper mapping
            var updated = await _uow.Repository<AssetAuditRecord>().GetAsync(r => r.Id == id, false, "AssetUnit,AssetUnit.AssetMaster");
            return MapToDto(updated.First());
        }

        public async Task<bool> DeleteAuditRecordAsync(int id)
        {
            var list = await _uow.Repository<AssetAuditRecord>().GetAsync(r => r.Id == id);
            var record = list.FirstOrDefault();
            if (record == null) return false;

            record.IsDeleted = true;
            record.LastModifiedAt = DateTime.UtcNow;
            await _uow.Repository<AssetAuditRecord>().UpdateAsync(record);
            await _uow.CompleteAsync();
            return true;
        }

        private static AssetAuditRecordDto MapToDto(AssetAuditRecord r) => new AssetAuditRecordDto
        {
            Id = r.Id,
            AssetUnitId = r.AssetUnitId,
            AssetCode = r.AssetUnit?.SerialNumber ?? string.Empty,
            SerialNumber = r.AssetUnit?.SerialNumber ?? string.Empty,
            AssetName = r.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
            AuditDate = r.AuditDate,
            VerifiedBy = r.VerifiedBy,
            ConditionStatus = r.ConditionStatus,
            Remarks = r.Remarks,
            AuditedByName = r.AuditedBy?.Username ?? string.Empty,
            CreatedAt = r.CreatedAt
        };
    }
}
