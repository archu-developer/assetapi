using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IVendorService
    {
        Task<IEnumerable<VendorDto>> GetAllVendorsAsync(string? status = null);
        Task<VendorDto?> GetVendorByIdAsync(int id);
        Task<VendorDto> CreateVendorAsync(CreateVendorDto dto, int createdByUserId);
        Task<VendorDto?> UpdateVendorAsync(int id, UpdateVendorDto dto);
        Task<bool> ToggleVendorStatusAsync(int id);
        Task<bool> DeleteVendorAsync(int id);
        Task<IEnumerable<VendorAssetDto>> GetVendorAssetsAsync(int vendorId);
        Task<VendorAssetDto> AddVendorAssetAsync(int vendorId, AddVendorAssetDto dto);
        Task<bool> RemoveVendorAssetAsync(int vendorId, int assetMasterId);
    }

    public interface IVendorContractService
    {
        Task<IEnumerable<VendorContractDto>> GetAllContractsAsync(int? vendorId = null, string? status = null);
        Task<VendorContractDto?> GetContractByIdAsync(int id);
        Task<VendorContractDto> CreateContractAsync(CreateVendorContractDto dto, int createdByUserId);
        Task<VendorContractDto?> UpdateContractAsync(int id, CreateVendorContractDto dto);
        Task<VendorContractDto?> ReviewContractAsync(int id, ReviewVendorContractDto dto, int reviewedByUserId);
        Task<bool> DeleteContractAsync(int id);
        Task<IEnumerable<VendorContractPaymentScheduleDto>> GetContractPaymentSchedulesAsync(int contractId);
        Task<IEnumerable<VendorContractPaymentScheduleDto>> GenerateContractPaymentScheduleAsync(int contractId);
        Task<VendorContractPaymentScheduleDto?> MarkContractPaymentPaidAsync(int scheduleId);
        Task<IEnumerable<VendorContractPaymentScheduleDto>> GetUpcomingContractPaymentsAsync(int daysAhead = 30);
        Task<IEnumerable<VendorContractPaymentScheduleDto>> GetContractPaymentHistoryAsync(int? vendorId = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null);
    }

    public interface IAssetProcurementService
    {
        Task<IEnumerable<AssetProcurementDto>> GetAllProcurementsAsync(int? vendorId = null, string? paymentStatus = null);
        Task<AssetProcurementDto?> GetProcurementByIdAsync(int id);
        Task<AssetProcurementDto> CreateProcurementAsync(CreateAssetProcurementDto dto, int procuredByUserId);
        Task<AssetProcurementDto?> UpdatePaymentAsync(int id, UpdatePaymentDto dto);
        Task<AssetProcurementDto?> ReceiveProcurementAsync(int id);
        Task<bool> DeleteProcurementAsync(int id);
        Task<IEnumerable<ProcurementPaymentHistoryDto>> GetPaymentHistoryAsync(int procurementId);
        Task<AssetProcurementInvoiceDto?> GetInvoiceAsync(int id);
        Task<IEnumerable<ProcurementPaymentScheduleDto>> GetPaymentSchedulesAsync(int procurementId);
        Task<IEnumerable<ProcurementPaymentScheduleDto>> GeneratePaymentScheduleAsync(int procurementId, GeneratePaymentScheduleDto dto);
        Task<ProcurementPaymentScheduleDto?> MarkSchedulePaidAsync(int scheduleId);
        Task<IEnumerable<ProcurementPaymentScheduleDto>> GetUpcomingPaymentSchedulesAsync(int daysAhead = 30);
    }

    public interface IAMCService
    {
        Task<IEnumerable<AMCContractDto>> GetAllAMCContractsAsync(int? assetUnitId = null, string? status = null);
        Task<AMCContractDto?> GetAMCContractByIdAsync(int id);
        Task<AMCContractDto> CreateAMCContractAsync(CreateAMCContractDto dto, int createdByUserId);
        Task<AMCContractDto?> UpdateAMCContractAsync(int id, CreateAMCContractDto dto);
        Task<bool> DeleteAMCContractAsync(int id);
        Task<IEnumerable<AMCContractDto>> GetExpiringAMCContractsAsync(int daysAhead = 30);
        // Payment schedule
        Task<IEnumerable<AmcPaymentScheduleDto>> GetAmcPaymentSchedulesAsync(int amcContractId);
        Task<IEnumerable<AmcPaymentScheduleDto>> GenerateAmcPaymentScheduleAsync(int amcContractId);
        Task<AmcPaymentScheduleDto?> MarkAmcPaymentPaidAsync(int scheduleId);
        Task<IEnumerable<AmcPaymentScheduleDto>> GetUpcomingAmcPaymentsAsync(int daysAhead = 30);
        Task<IEnumerable<AmcPaymentScheduleDto>> GetAmcPaymentHistoryAsync(int? vendorId = null, int? assetUnitId = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null);
    }

    public interface IMaintenanceService
    {
        Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetAllSchedulesAsync(int? assetUnitId = null, string? status = null);
        Task<PreventiveMaintenanceScheduleDto?> GetScheduleByIdAsync(int id);
        Task<PreventiveMaintenanceScheduleDto> CreateScheduleAsync(CreatePMScheduleDto dto, int createdByUserId);
        Task<PreventiveMaintenanceScheduleDto?> UpdateScheduleAsync(int id, CreatePMScheduleDto dto);
        Task<bool> DeleteScheduleAsync(int id);
        Task<MaintenanceHistoryDto> CompleteMaintenanceAsync(int scheduleId, CompleteMaintenanceDto dto, int recordedByUserId);
        Task<IEnumerable<MaintenanceHistoryDto>> GetMaintenanceHistoryAsync(int? assetUnitId = null);
        Task<MaintenanceHistoryDto?> GetMaintenanceHistoryByIdAsync(int id);
        Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetOverdueSchedulesAsync();
        Task<IEnumerable<PreventiveMaintenanceScheduleDto>> GetUpcomingSchedulesAsync(int daysAhead = 15);
        Task<IEnumerable<MaintenanceDashboardAlertDto>> GetDashboardAlertsAsync();
        // Billing schedules
        Task<IEnumerable<MaintenanceBillingScheduleDto>> GetBillingSchedulesAsync(int maintenanceScheduleId);
        Task<IEnumerable<MaintenanceBillingScheduleDto>> GenerateBillingScheduleAsync(int maintenanceScheduleId, GenerateMaintenanceBillingDto dto);
        Task<MaintenanceBillingScheduleDto?> MarkBillingPaidAsync(int billingId);
        Task<IEnumerable<MaintenanceBillingScheduleDto>> GetUpcomingBillingsAsync(int daysAhead = 30);
        Task<MaintenanceReportDto> GetMaintenanceReportAsync(int month, int year);
    }

    public interface IDepreciationService
    {
        Task<IEnumerable<AssetDepreciationDto>> GetAllDepreciationsAsync(int? assetUnitId = null);
        Task<AssetDepreciationDto?> GetDepreciationByIdAsync(int id);
        Task<AssetDepreciationDto> CreateDepreciationAsync(CreateDepreciationDto dto, int createdByUserId);
        Task<AssetDepreciationDto?> UpdateDepreciationAsync(int id, CreateDepreciationDto dto);
        Task<AssetDepreciationDto?> RecalculateDepreciationAsync(int id);
        Task<bool> DeleteDepreciationAsync(int id);
    }

    public interface IAuditService
    {
        Task<IEnumerable<AssetAuditRecordDto>> GetAuditHistoryAsync(int? assetUnitId = null);
        Task<AssetAuditRecordDto?> GetAuditRecordByIdAsync(int id);
        Task<AssetAuditRecordDto> CreateAuditRecordAsync(CreateAuditRecordDto dto, int auditedByUserId);
        Task<AssetAuditRecordDto?> UpdateAuditRecordAsync(int id, CreateAuditRecordDto dto);
        Task<bool> DeleteAuditRecordAsync(int id);
    }
}
