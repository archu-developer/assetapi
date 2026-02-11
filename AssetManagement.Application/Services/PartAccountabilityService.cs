using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class Result
    {
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }

        public static Result Ok() => new Result { IsSuccess = true };
        public static Result Fail(string error) => new Result { IsSuccess = false, ErrorMessage = error };
    }

    /// <summary>
    /// Domain service for managing spare part accountability and custody.
    /// Enforces business rules:
    /// 1. Only ONE active accountability record per part instance (if tracked individually)
    /// 2. All transfers must close previous record and create new one atomically
    /// </summary>
    public class PartAccountabilityService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PartAccountabilityService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Result> TransferAccountability(
            int sparePartId,
            ResponsibilityType newType,
            int? targetBranchId,
            int? targetVehicleId,
            int? targetSupplierId,
            string? notes,
            int userId)
        {
            try
            {
                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(sparePartId);

                if (part == null || (part.GetType().GetProperty("IsDeleted") != null && (bool)part.GetType().GetProperty("IsDeleted")!.GetValue(part)!))
                    return Result.Fail($"Part {sparePartId} not found");

                var activeRecords = await _unitOfWork.Repository<InventoryResponsibilityRecord>()
                    .GetAsync(r => r.PartMasterId == sparePartId && r.EndDate == null);
                var activeRecord = activeRecords.FirstOrDefault();

                if (activeRecord != null && activeRecord.Type == newType)
                    return Result.Fail($"Part is already in {newType} state");

                if (activeRecord != null)
                {
                    activeRecord.EndDate = DateTime.UtcNow;
                    await _unitOfWork.Repository<InventoryResponsibilityRecord>().UpdateAsync(activeRecord);
                }

                var newRecord = new InventoryResponsibilityRecord
                {
                    CompanyId = part.CompanyId,
                    PartMasterId = sparePartId,
                    Type = newType,
                    BranchId = targetBranchId,
                    VehicleId = targetVehicleId,
                    SupplierId = targetSupplierId,
                    StartDate = DateTime.UtcNow,
                    EndDate = null,
                    Notes = notes,
                    RecordedById = userId
                };

                await _unitOfWork.Repository<InventoryResponsibilityRecord>().AddAsync(newRecord);
                await _unitOfWork.CompleteAsync();

                return Result.Ok();
            }
            catch (Exception ex)
            {
                return Result.Fail($"Failed to transfer accountability: {ex.Message}");
            }
        }

        public async Task<ResponsibilityType?> GetCurrentAccountability(int sparePartId)
        {
            var activeRecords = await _unitOfWork.Repository<InventoryResponsibilityRecord>()
                .GetAsync(r => r.PartMasterId == sparePartId && r.EndDate == null);
            var activeRecord = activeRecords.FirstOrDefault();

            return activeRecord?.Type;
        }

        public async Task<IReadOnlyList<InventoryResponsibilityRecord>> GetAccountabilityHistory(int sparePartId)
        {
            var history = await _unitOfWork.Repository<InventoryResponsibilityRecord>()
                .GetAsync(r => r.PartMasterId == sparePartId);
            
            return history.OrderByDescending(r => r.StartDate).ToList();
        }
    }
}
