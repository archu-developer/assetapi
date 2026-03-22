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
    public class EmiService : IEmiService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;
        private readonly IAssetLifecycleService _lifecycleService;

        public EmiService(IUnitOfWork unitOfWork, ITenantService tenantService, IAssetLifecycleService lifecycleService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
            _lifecycleService = lifecycleService;
        }

        public async Task<EmiScheduleDto> CreateEmiScheduleAsync(CreateEmiScheduleDto dto, int adminUserId)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;
            var unit = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => u.Id == dto.AssetUnitId, false, "AssetMaster");
            var assetUnit = unit.FirstOrDefault();
            if (assetUnit == null) throw new InvalidOperationException("Asset unit not found.");
            if (assetUnit.Status != "Available") throw new InvalidOperationException("Asset unit is not available for EMI (current status: " + assetUnit.Status + ").");

            var monthlyAmount = dto.TotalAmount / dto.TotalInstallments;

            var schedule = new EmiSchedule
            {
                CompanyId = companyId,
                AssetUnitId = dto.AssetUnitId,
                VendorId = dto.VendorId,
                TotalInstallments = dto.TotalInstallments,
                TotalAmount = dto.TotalAmount,
                MonthlyAmount = monthlyAmount,
                Status = "Active"
            };

            await _unitOfWork.Repository<EmiSchedule>().AddAsync(schedule);
            await _unitOfWork.CompleteAsync();

            // Create payment installments
            for (int i = 1; i <= dto.TotalInstallments; i++)
            {
                var payment = new EmiPayment
                {
                    CompanyId = companyId,
                    EmiScheduleId = schedule.Id,
                    InstallmentNumber = i,
                    DueDate = DateTime.UtcNow.Date.AddMonths(i),
                    Amount = monthlyAmount,
                    PenaltyAmount = 0,
                    Status = "Pending"
                };
                await _unitOfWork.Repository<EmiPayment>().AddAsync(payment);
            }

            // Update asset unit — mark as Assigned (on EMI, not freely available)
            assetUnit.PurchaseType = "EMI";
            assetUnit.Status = "Assigned";
            await _unitOfWork.Repository<AssetUnit>().UpdateAsync(assetUnit);

            await _unitOfWork.CompleteAsync();

            // Log lifecycle event
            await _lifecycleService.LogEventAsync(dto.AssetUnitId, "EmiCreated",
                $"EMI schedule created. {dto.TotalInstallments} installments of {monthlyAmount:C}. Total: {dto.TotalAmount:C}",
                null, adminUserId);

            return await GetScheduleByIdAsync(schedule.Id) ?? throw new InvalidOperationException("Failed to create EMI schedule");
        }

        public async Task<EmiScheduleDto?> RecordPaymentAsync(int scheduleId, RecordEmiPaymentDto dto, int adminUserId)
        {
            var payment = await _unitOfWork.Repository<EmiPayment>().GetByIdAsync(dto.PaymentId);
            if (payment == null) throw new InvalidOperationException("Payment not found.");
            if (payment.EmiScheduleId != scheduleId) throw new InvalidOperationException("Payment does not belong to this schedule.");
            if (payment.Status == "Paid") throw new InvalidOperationException("Payment already recorded.");

            payment.Status = "Paid";
            payment.PaidAt = DateTime.UtcNow;
            if (dto.PenaltyAmount.HasValue && dto.PenaltyAmount > 0)
                payment.PenaltyAmount = dto.PenaltyAmount.Value;

            await _unitOfWork.Repository<EmiPayment>().UpdateAsync(payment);

            // Check if all payments are complete
            var allPayments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.EmiScheduleId == scheduleId);
            if (allPayments.All(p => p.Status == "Paid"))
            {
                var schedule = await _unitOfWork.Repository<EmiSchedule>().GetByIdAsync(scheduleId);
                if (schedule != null)
                {
                    schedule.Status = "Completed";
                    await _unitOfWork.Repository<EmiSchedule>().UpdateAsync(schedule);

                    // All EMIs paid — asset is now permanently owned by the branch
                    var emiUnit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(schedule.AssetUnitId);
                    if (emiUnit != null)
                    {
                        emiUnit.Status = "Transferred";
                        await _unitOfWork.Repository<AssetUnit>().UpdateAsync(emiUnit);
                    }
                }
            }

            await _unitOfWork.CompleteAsync();

            // Log lifecycle event
            var sch = await _unitOfWork.Repository<EmiSchedule>().GetByIdAsync(scheduleId);
            if (sch != null)
            {
                await _lifecycleService.LogEventAsync(sch.AssetUnitId, "EmiPayment",
                    $"EMI installment #{payment.InstallmentNumber} paid. Amount: {payment.Amount:C}. Penalty: {payment.PenaltyAmount:C}",
                    null, adminUserId);
            }

            return await GetScheduleByIdAsync(scheduleId);
        }

        public async Task<bool> ApplyPenaltyAsync(int paymentId, decimal penaltyAmount, int adminUserId)
        {
            var payment = await _unitOfWork.Repository<EmiPayment>().GetByIdAsync(paymentId);
            if (payment == null) return false;

            payment.PenaltyAmount = penaltyAmount;
            payment.Status = "Overdue";
            await _unitOfWork.Repository<EmiPayment>().UpdateAsync(payment);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<EmiScheduleDto>> GetAllSchedulesAsync(string? status = null)
        {
            var schedules = string.IsNullOrEmpty(status)
                ? await _unitOfWork.Repository<EmiSchedule>().GetAllAsync()
                : await _unitOfWork.Repository<EmiSchedule>().GetAsync(s => s.Status == status);

            var result = new List<EmiScheduleDto>();
            foreach (var s in schedules.OrderByDescending(s => s.CreatedAt))
                result.Add(await MapToDto(s));
            return result;
        }

        public async Task<IEnumerable<EmiScheduleDto>> GetBranchSchedulesAsync(int vendorId)
        {
            var schedules = await _unitOfWork.Repository<EmiSchedule>()
                .GetAsync(s => s.VendorId == vendorId);
            var result = new List<EmiScheduleDto>();
            foreach (var s in schedules.OrderByDescending(s => s.CreatedAt))
                result.Add(await MapToDto(s));
            return result;
        }

        public async Task<EmiScheduleDto?> GetScheduleByIdAsync(int scheduleId)
        {
            var schedule = await _unitOfWork.Repository<EmiSchedule>().GetByIdAsync(scheduleId);
            if (schedule == null) return null;
            return await MapToDto(schedule);
        }

        public async Task<IEnumerable<EmiPaymentDto>> GetOverduePaymentsAsync()
        {
            var today = DateTime.UtcNow.Date;
            var payments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.Status == "Pending" && p.DueDate < today);
            return payments.OrderBy(p => p.DueDate).Select(p => new EmiPaymentDto
            {
                Id = p.Id,
                InstallmentNumber = p.InstallmentNumber,
                DueDate = p.DueDate,
                Amount = p.Amount,
                PenaltyAmount = p.PenaltyAmount,
                Status = "Overdue",
                PaidAt = p.PaidAt
            }).ToList();
        }

        public async Task<IEnumerable<UpcomingEmiPaymentDto>> GetUpcomingEmiPaymentsAsync(int daysAhead = 60)
        {
            var today = DateTime.UtcNow;
            var cutoff = today.AddDays(daysAhead + 1);
            var payments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.Status == "Pending" && p.DueDate < cutoff,
                    false, "EmiSchedule,EmiSchedule.AssetUnit,EmiSchedule.AssetUnit.AssetMaster,EmiSchedule.Vendor");
            return payments.OrderBy(p => p.DueDate).Select(p => new UpcomingEmiPaymentDto
            {
                Id = p.Id,
                EmiScheduleId = p.EmiScheduleId,
                InstallmentNumber = p.InstallmentNumber,
                DueDate = p.DueDate,
                Amount = p.Amount,
                PenaltyAmount = p.PenaltyAmount,
                Status = p.DueDate < today ? "Overdue" : "Pending",
                AssetName = p.EmiSchedule?.AssetUnit?.AssetMaster?.AssetName ?? string.Empty,
                SerialNumber = p.EmiSchedule?.AssetUnit?.SerialNumber ?? string.Empty,
                VendorName = p.EmiSchedule?.Vendor?.VendorName ?? string.Empty,
            }).ToList();
        }

        private async Task<EmiScheduleDto> MapToDto(EmiSchedule schedule)
        {
            var units = await _unitOfWork.Repository<AssetUnit>().GetAsync(
                u => u.Id == schedule.AssetUnitId, false, "AssetMaster");
            var unit = units.FirstOrDefault();
            var vendor = await _unitOfWork.Repository<Vendor>().GetByIdAsync(schedule.VendorId);
            var payments = await _unitOfWork.Repository<EmiPayment>()
                .GetAsync(p => p.EmiScheduleId == schedule.Id);

            var today = DateTime.UtcNow.Date;
            return new EmiScheduleDto
            {
                Id = schedule.Id,
                AssetUnitId = schedule.AssetUnitId,
                SerialNumber = unit?.SerialNumber ?? "",
                AssetName = unit?.AssetMaster?.AssetName ?? "",
                VendorId = schedule.VendorId,
                VendorName = vendor?.VendorName ?? "",
                TotalInstallments = schedule.TotalInstallments,
                TotalAmount = schedule.TotalAmount,
                MonthlyAmount = schedule.MonthlyAmount,
                Status = schedule.Status,
                PaidCount = payments.Count(p => p.Status == "Paid"),
                OverdueCount = payments.Count(p => p.Status == "Overdue" || (p.Status == "Pending" && p.DueDate < today)),
                TotalPaid = payments.Where(p => p.Status == "Paid").Sum(p => p.Amount + p.PenaltyAmount),
                TotalPending = payments.Where(p => p.Status != "Paid").Sum(p => p.Amount),
                Payments = payments.OrderBy(p => p.InstallmentNumber).Select(p => new EmiPaymentDto
                {
                    Id = p.Id,
                    InstallmentNumber = p.InstallmentNumber,
                    DueDate = p.DueDate,
                    Amount = p.Amount,
                    PenaltyAmount = p.PenaltyAmount,
                    Status = p.Status == "Pending" && p.DueDate < today ? "Overdue" : p.Status,
                    PaidAt = p.PaidAt
                }).ToList(),
                CreatedAt = schedule.CreatedAt
            };
        }
    }
}
