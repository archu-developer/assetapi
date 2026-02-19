using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs.ServiceJob;
using AssetManagement.Domain.Entities;

namespace AssetManagement.Application.Interfaces
{
    public interface IServiceJobService
    {
        Task<ServiceJob> InitiateIntakeAsync(ServiceJobIntakeDto intakeDto);
        Task<IEnumerable<ServiceJob>> GetAllJobsAsync();
        Task<ServiceJob?> GetJobByIdAsync(int id);
        // Add other methods as needed: UpdateStatus, AddLog, etc.
    }
}
