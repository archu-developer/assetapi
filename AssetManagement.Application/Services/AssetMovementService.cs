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
    public class AssetMovementService : IAssetMovementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public AssetMovementService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<AssetMovementRequest> RequestTransferAsync(AssetMovementRequest request)
        {
            request.CompanyId = _tenantService.GetCompanyId() ?? 0;
            request.Status = "REQUESTED";
            
            // Validate availability at source
            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == request.AssetMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();
            
            if (sourceStock == null || sourceStock.AvailableQuantity < request.Quantity)
                throw new InvalidOperationException("Insufficient stock at source branch.");

            await _unitOfWork.Repository<AssetMovementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<AssetMovementRequest?> ApproveTransferAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<AssetMovementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            request.Status = "APPROVED";
            await _unitOfWork.Repository<AssetMovementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<AssetMovementRequest?> DispatchPartsAsync(int requestId)
        {
            var request = await _unitOfWork.Repository<AssetMovementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "APPROVED") return null;

            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == request.AssetMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();

            if (sourceStock == null || sourceStock.AvailableQuantity < request.Quantity)
                throw new InvalidOperationException("Stock no longer available for dispatch.");

            // Reserve stock at source
            sourceStock.AvailableQuantity -= request.Quantity;
            sourceStock.ReservedQuantity += request.Quantity;
            await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

            request.Status = "DISPATCHED";
            request.DispatchDate = DateTime.UtcNow;
            await _unitOfWork.Repository<AssetMovementRequest>().UpdateAsync(request);
            
            // Audit Source Out
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(request.AssetMasterId);
            await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
            {
                CompanyId = request.CompanyId,
                BranchId = request.SourceBranchId,
                AssetMasterId = request.AssetMasterId,
                Quantity = -request.Quantity,
                DeltaQuantity = -request.Quantity,
                Type = TransactionType.TransferOut,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Dispatched to Branch {request.TargetBranchId} (Req: {request.Id}). NO COST RECALC.",
                UnitCost = asset?.WeightedAverageCost ?? 0,
                UnitPrice = 0,
                CreatedById = 0
            });

            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<AssetMovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<AssetMovementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "DISPATCHED") return null;

            // 1. Release from Source Reservation
            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == request.AssetMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();
            if (sourceStock != null)
            {
                sourceStock.ReservedQuantity -= request.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);
            }

            // 2. Increase Target Available
            var targetStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == request.AssetMasterId && s.BranchId == request.TargetBranchId);
            var targetStock = targetStocks.FirstOrDefault();

            if (targetStock == null)
            {
                targetStock = new BranchStock
                {
                    CompanyId = request.CompanyId,
                    AssetMasterId = request.AssetMasterId,
                    BranchId = request.TargetBranchId,
                    AvailableQuantity = request.Quantity,
                    MinimumStockLevel = 5,
                    RowVersion = new byte[0]
                };
                await _unitOfWork.Repository<BranchStock>().AddAsync(targetStock);
            }
            else
            {
                targetStock.AvailableQuantity += request.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(targetStock);
            }

            request.Status = "RECEIVED";
            request.ReceivedDate = DateTime.UtcNow;
            await _unitOfWork.Repository<AssetMovementRequest>().UpdateAsync(request);

            // Audit Target In
            var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(request.AssetMasterId);
            await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
            {
                CompanyId = request.CompanyId,
                BranchId = request.TargetBranchId,
                AssetMasterId = request.AssetMasterId,
                Quantity = request.Quantity,
                DeltaQuantity = request.Quantity,
                Type = TransactionType.TransferIn,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Received from Branch {request.SourceBranchId} (Req: {request.Id}). NO COST RECALC.",
                UnitCost = asset?.WeightedAverageCost ?? 0,
                UnitPrice = 0,
                CreatedById = userId
            });

            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<IEnumerable<AssetMovementRequest>> GetPendingMovementsAsync()
        {
            return await _unitOfWork.Repository<AssetMovementRequest>()
                .GetAsync(m => m.Status != "RECEIVED");
        }

        public async Task<IEnumerable<StockTransaction>> GetMovementHistoryAsync(int assetMasterId)
        {
            return await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.AssetMasterId == assetMasterId &&
                               (t.Type == TransactionType.TransferOut || t.Type == TransactionType.TransferIn));
        }

        // ── Phase 2: Admin-Initiated Transfer (Push Model) ──

        public async Task<List<TransferDto>> CreateAdminTransferAsync(int adminUserId, CreateTransferDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var transfers = new List<TransferDto>();

            foreach (var item in dto.Items)
            {
                // Validate source stock
                var sourceStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.AssetMasterId == item.AssetMasterId && s.BranchId == dto.SourceBranchId);
                var sourceStock = sourceStocks.FirstOrDefault();
                if (sourceStock == null || sourceStock.AvailableQuantity < item.Quantity)
                    throw new InvalidOperationException($"Insufficient stock for asset {item.AssetMasterId} at source branch.");

                // Create movement (auto-approved since admin-initiated)
                var movement = new AssetMovementRequest
                {
                    CompanyId = companyId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = item.Quantity,
                    SourceBranchId = dto.SourceBranchId,
                    TargetBranchId = dto.TargetBranchId,
                    Status = "APPROVED",
                    Reason = dto.Remarks ?? "Admin Allocation",
                    TransferType = TransferTypes.AdminAllocation,
                    AssetRequestItemId = null,
                    RequestedById = adminUserId
                };

                await _unitOfWork.Repository<AssetMovementRequest>().AddAsync(movement);
                await _unitOfWork.CompleteAsync();

                // Auto-dispatch
                sourceStock.AvailableQuantity -= item.Quantity;
                sourceStock.ReservedQuantity += item.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = -item.Quantity,
                    DeltaQuantity = -item.Quantity,
                    Type = TransactionType.TransferOut,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Admin Allocation to Branch {dto.TargetBranchId} (Mov: {movement.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                movement.Status = "DISPATCHED";
                movement.DispatchDate = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetMovementRequest>().UpdateAsync(movement);
                await _unitOfWork.CompleteAsync();

                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.TargetBranchId);

                transfers.Add(new TransferDto
                {
                    Id = movement.Id,
                    AssetMasterId = item.AssetMasterId,
                    AssetNumber = asset?.AssetNumber ?? "",
                    AssetName = asset?.AssetName ?? "",
                    Quantity = item.Quantity,
                    SourceBranchName = sourceBranch?.Name ?? "",
                    TargetBranchName = targetBranch?.Name ?? "",
                    Status = movement.Status,
                    TransferType = movement.TransferType,
                    Reason = movement.Reason,
                    DispatchDate = movement.DispatchDate,
                    CreatedAt = movement.CreatedAt
                });
            }

            return transfers;
        }

        public async Task<IEnumerable<TransferDto>> GetAllTransfersAsync()
        {
            var movements = await _unitOfWork.Repository<AssetMovementRequest>().GetAllAsync();
            return await MapTransfersAsync(movements);
        }

        public async Task<IEnumerable<TransferDto>> GetBranchTransfersAsync(int branchId)
        {
            var movements = await _unitOfWork.Repository<AssetMovementRequest>()
                .GetAsync(m => m.TargetBranchId == branchId);
            return await MapTransfersAsync(movements);
        }

        public async Task<IEnumerable<StockTransaction>> GetBranchTransferHistoryAsync(int branchId)
        {
            return await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.BranchId == branchId && t.Type == TransactionType.TransferIn);
        }

        private async Task<List<TransferDto>> MapTransfersAsync(IReadOnlyList<AssetMovementRequest> movements)
        {
            var result = new List<TransferDto>();
            foreach (var m in movements.OrderByDescending(x => x.CreatedAt))
            {
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(m.AssetMasterId);
                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.TargetBranchId);

                result.Add(new TransferDto
                {
                    Id = m.Id,
                    AssetMasterId = m.AssetMasterId,
                    AssetNumber = asset?.AssetNumber ?? "",
                    AssetName = asset?.AssetName ?? "",
                    Quantity = m.Quantity,
                    SourceBranchName = sourceBranch?.Name ?? "",
                    TargetBranchName = targetBranch?.Name ?? "",
                    Status = m.Status,
                    TransferType = m.TransferType ?? TransferTypes.AdminAllocation,
                    AssetRequestItemId = m.AssetRequestItemId,
                    Reason = m.Reason,
                    DispatchDate = m.DispatchDate,
                    ReceivedDate = m.ReceivedDate,
                    CreatedAt = m.CreatedAt
                });
            }
            return result;
        }
    }
}
