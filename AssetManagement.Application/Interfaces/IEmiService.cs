using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IEmiService
    {
        Task<EmiScheduleDto> CreateEmiScheduleAsync(CreateEmiScheduleDto dto, int adminUserId);
        Task<EmiScheduleDto?> RecordPaymentAsync(int scheduleId, RecordEmiPaymentDto dto, int adminUserId);
        Task<bool> ApplyPenaltyAsync(int paymentId, decimal penaltyAmount, int adminUserId);
        Task<IEnumerable<EmiScheduleDto>> GetAllSchedulesAsync(string? status = null);
        Task<IEnumerable<EmiScheduleDto>> GetBranchSchedulesAsync(int branchId);
        Task<EmiScheduleDto?> GetScheduleByIdAsync(int scheduleId);
        Task<IEnumerable<EmiPaymentDto>> GetOverduePaymentsAsync();
        Task<IEnumerable<UpcomingEmiPaymentDto>> GetUpcomingEmiPaymentsAsync(int daysAhead = 60);
    }
}
