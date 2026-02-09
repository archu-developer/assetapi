using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class MovementService : IMovementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public MovementService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<MovementRequest> RequestTransferAsync(MovementRequest request)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            request.CompanyId = companyId;
            request.Status = "REQUESTED";

            // Data Integrity Lock: Check for existing pending movements
            var existingPending = await _unitOfWork.Repository<MovementRequest>()
                .GetAsync(m => m.AssetId == request.AssetId && m.Status != "RECEIVED");

            if (existingPending.Any())
            {
                throw new InvalidOperationException("Asset already has an active movement protocol in progress. Resolve existing transit before initiating new transfer.");
            }

            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(request.AssetId);
            if (asset != null)
            {
                request.SourceBranchId = asset.BranchId;
            }

            await _unitOfWork.Repository<MovementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<MovementRequest?> ApproveTransferAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<MovementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            request.Status = "APPROVED";
            await _unitOfWork.Repository<MovementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<MovementRequest?> DispatchAssetAsync(int requestId)
        {
            var request = await _unitOfWork.Repository<MovementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            request.Status = "DISPATCHED";
            request.DispatchDate = DateTime.UtcNow;
            
            await _unitOfWork.Repository<MovementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<MovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<MovementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(request.AssetId);
            if (asset == null) return null;

            var sourceBranch = asset.BranchId;
            asset.BranchId = request.TargetBranchId;
            if (request.TargetDepartmentId.HasValue) asset.DepartmentId = request.TargetDepartmentId;
            if (request.TargetEmployeeId.HasValue) asset.CurrentEmployeeId = request.TargetEmployeeId;

            request.Status = "RECEIVED";
            request.ReceivedDate = DateTime.UtcNow;

            var movementEvent = new AssetEvent
            {
                CompanyId = request.CompanyId,
                AssetId = request.AssetId,
                ActionType = "MOVEMENT",
                Description = $"Branch Transfer: {request.Reason}",
                SourceLocation = $"Branch: {sourceBranch}",
                TargetLocation = $"Branch: {request.TargetBranchId}",
                PerformedBy = userId.ToString(),
                DeviceInfo = "API Node",
                IPAddress = "127.0.0.1",
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);
            await _unitOfWork.Repository<MovementRequest>().UpdateAsync(request);
            await _unitOfWork.Repository<AssetEvent>().AddAsync(movementEvent);
            await _unitOfWork.CompleteAsync();

            return request;
        }

        public async Task<IEnumerable<MovementRequest>> GetPendingMovementsAsync()
        {
            return await _unitOfWork.Repository<MovementRequest>()
                .GetAsync(m => m.Status != "RECEIVED");
        }

        public async Task<IEnumerable<AssetEvent>> GetMovementHistoryAsync(int assetId)
        {
            return await _unitOfWork.Repository<AssetEvent>().GetAsync(e => e.AssetId == assetId && e.ActionType == "MOVEMENT");
        }
    }
}
