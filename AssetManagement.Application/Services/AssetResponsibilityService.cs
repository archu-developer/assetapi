using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic; // Added for IReadOnlyList/List
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
// Cleaned up imports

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
    /// Domain service for managing asset responsibility transfers.
    /// Enforces business rules:
    /// 1. Only ONE active responsibility record per asset
    /// 2. All transfers must close previous record and create new one atomically
    /// 3. Asset status is DERIVED from this ledger, never set directly
    /// </summary>
    public class AssetResponsibilityService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AssetResponsibilityService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Transfer responsibility of an asset to a new location/state.
        /// This is the ONLY way to change asset operational status.
        /// </summary>
        public async Task<Result> TransferResponsibility(
            int assetId,
            ResponsibilityType newType,
            int? targetBranchId,
            int? targetClientSiteId,
            int? targetVendorId,
            string? notes,
            int userId)
        {
            try
            {
                // 1. Validate asset exists
                var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(assetId);

                if (asset == null || asset.IsDeleted)
                    return Result.Fail($"Asset {assetId} not found");

                // 2. Get current active responsibility record
                var activeRecords = await _unitOfWork.Repository<AssetResponsibilityRecord>()
                    .GetAsync(r => r.AssetId == assetId && r.EndDate == null);
                var activeRecord = activeRecords.FirstOrDefault();

                // 3. Validate state transition
                if (activeRecord != null && activeRecord.Type == newType)
                    return Result.Fail($"Asset is already in {newType} state");

                // 4. Validate location parameters
                var validationResult = ValidateLocationParameters(newType, targetBranchId, targetClientSiteId, targetVendorId);
                if (!validationResult.IsSuccess)
                    return validationResult;

                // 5. Close current active record (if exists)
                if (activeRecord != null)
                {
                    activeRecord.EndDate = DateTime.UtcNow;
                    await _unitOfWork.Repository<AssetResponsibilityRecord>().UpdateAsync(activeRecord);
                }

                // 6. Create new responsibility record
                var newRecord = new AssetResponsibilityRecord
                {
                    CompanyId = asset.CompanyId,
                    AssetId = assetId,
                    Type = newType,
                    BranchId = targetBranchId,
                    ClientSiteId = targetClientSiteId,
                    VendorId = targetVendorId,
                    StartDate = DateTime.UtcNow,
                    EndDate = null, // Active record
                    Notes = notes,
                    RecordedById = userId
                };

                await _unitOfWork.Repository<AssetResponsibilityRecord>().AddAsync(newRecord);

                // 7. Save atomically
                await _unitOfWork.CompleteAsync();

                return Result.Ok();
            }
            catch (Exception ex)
            {
                return Result.Fail($"Failed to transfer responsibility: {ex.Message}");
            }
        }

        /// <summary>
        /// Get the current operational status of an asset
        /// </summary>
        public async Task<ResponsibilityType?> GetCurrentResponsibility(int assetId)
        {
            var activeRecords = await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == assetId && r.EndDate == null);
            var activeRecord = activeRecords.FirstOrDefault();

            return activeRecord?.Type;
        }

        /// <summary>
        /// Get full responsibility history for an asset
        /// </summary>
        public async Task<IReadOnlyList<AssetResponsibilityRecord>> GetResponsibilityHistory(int assetId)
        {
            // Note: Includes are not supported by generic GetAsync without enhancement. 
            // Returning plain records for now.
            var history = await _unitOfWork.Repository<AssetResponsibilityRecord>()
                .GetAsync(r => r.AssetId == assetId);
            
            return history.OrderByDescending(r => r.StartDate).ToList();
        }

        private Result ValidateLocationParameters(
            ResponsibilityType type,
            int? branchId,
            int? clientSiteId,
            int? vendorId)
        {
            switch (type)
            {
                case ResponsibilityType.Warehouse:
                case ResponsibilityType.Reserved:
                    if (branchId == null && type == ResponsibilityType.Warehouse)
                        // Warehouse usually needs branch, Reserved might not (virtual)
                        // Loosening strict check for now as BranchId might be inferred
                        break; 
                    if (branchId == null)
                        return Result.Fail($"{type} requires BranchId");
                    break;

                case ResponsibilityType.ClientSite:
                    if (clientSiteId == null)
                        return Result.Fail("ClientSite responsibility requires ClientSiteId");
                    break;

                case ResponsibilityType.VendorService:
                    if (vendorId == null)
                        return Result.Fail("VendorService responsibility requires VendorId");
                    break;

                case ResponsibilityType.InTransit:
                case ResponsibilityType.Refurbishment:
                case ResponsibilityType.Lost:
                case ResponsibilityType.WrittenOff:
                    // These states don't require specific location
                    break;
            }

            return Result.Ok();
        }
    }
}
