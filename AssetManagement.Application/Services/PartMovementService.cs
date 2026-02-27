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
    public class PartMovementService : IPartMovementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public PartMovementService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<PartMovementRequest> RequestTransferAsync(PartMovementRequest request)
        {
            request.CompanyId = _tenantService.GetCompanyId() ?? 0;
            request.Status = "REQUESTED";
            
            // Validate availability at source
            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == request.PartMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();
            
            if (sourceStock == null || sourceStock.AvailableQuantity < request.Quantity)
                throw new InvalidOperationException("Insufficient stock at source branch.");

            await _unitOfWork.Repository<PartMovementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<PartMovementRequest?> ApproveTransferAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<PartMovementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            request.Status = "APPROVED";
            await _unitOfWork.Repository<PartMovementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<PartMovementRequest?> DispatchPartsAsync(int requestId)
        {
            var request = await _unitOfWork.Repository<PartMovementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "APPROVED") return null;

            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == request.PartMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();

            if (sourceStock == null || sourceStock.AvailableQuantity < request.Quantity)
                throw new InvalidOperationException("Stock no longer available for dispatch.");

            // Reserve stock at source
            sourceStock.AvailableQuantity -= request.Quantity;
            sourceStock.ReservedQuantity += request.Quantity;
            await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

            request.Status = "DISPATCHED";
            request.DispatchDate = DateTime.UtcNow;
            await _unitOfWork.Repository<PartMovementRequest>().UpdateAsync(request);
            
            // Audit Source Out
            var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(request.PartMasterId);
            await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
            {
                CompanyId = request.CompanyId,
                BranchId = request.SourceBranchId,
                PartMasterId = request.PartMasterId,
                Quantity = -request.Quantity,
                DeltaQuantity = -request.Quantity,
                Type = TransactionType.TransferOut,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Dispatched to Branch {request.TargetBranchId} (Req: {request.Id}). NO COST RECALC.",
                UnitCost = part?.WeightedAverageCost ?? 0,
                UnitPrice = 0,
                CreatedById = 0
            });

            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<PartMovementRequest?> AcknowledgeReceiptAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<PartMovementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "DISPATCHED") return null;

            // 1. Release from Source Reservation
            var sourceStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == request.PartMasterId && s.BranchId == request.SourceBranchId);
            var sourceStock = sourceStocks.FirstOrDefault();
            if (sourceStock != null)
            {
                sourceStock.ReservedQuantity -= request.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);
            }

            // 2. Increase Target Available
            var targetStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == request.PartMasterId && s.BranchId == request.TargetBranchId);
            var targetStock = targetStocks.FirstOrDefault();

            if (targetStock == null)
            {
                targetStock = new BranchStock
                {
                    CompanyId = request.CompanyId,
                    PartMasterId = request.PartMasterId,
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
            await _unitOfWork.Repository<PartMovementRequest>().UpdateAsync(request);

            // Audit Target In
            var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(request.PartMasterId);
            await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
            {
                CompanyId = request.CompanyId,
                BranchId = request.TargetBranchId,
                PartMasterId = request.PartMasterId,
                Quantity = request.Quantity,
                DeltaQuantity = request.Quantity,
                Type = TransactionType.TransferIn,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Received from Branch {request.SourceBranchId} (Req: {request.Id}). NO COST RECALC.",
                UnitCost = part?.WeightedAverageCost ?? 0,
                UnitPrice = 0,
                CreatedById = userId
            });

            await _unitOfWork.CompleteAsync();
            return request;
        }

        public async Task<IEnumerable<PartMovementRequest>> GetPendingMovementsAsync()
        {
            return await _unitOfWork.Repository<PartMovementRequest>()
                .GetAsync(m => m.Status != "RECEIVED");
        }

        public async Task<IEnumerable<StockTransaction>> GetMovementHistoryAsync(int partMasterId)
        {
            return await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.PartMasterId == partMasterId &&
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
                    .GetAsync(s => s.PartMasterId == item.PartMasterId && s.BranchId == dto.SourceBranchId);
                var sourceStock = sourceStocks.FirstOrDefault();
                if (sourceStock == null || sourceStock.AvailableQuantity < item.Quantity)
                    throw new InvalidOperationException($"Insufficient stock for part {item.PartMasterId} at source branch.");

                // Create movement (auto-approved since admin-initiated)
                var movement = new PartMovementRequest
                {
                    CompanyId = companyId,
                    PartMasterId = item.PartMasterId,
                    Quantity = item.Quantity,
                    SourceBranchId = dto.SourceBranchId,
                    TargetBranchId = dto.TargetBranchId,
                    Status = "APPROVED",
                    Reason = dto.Remarks ?? "Admin Allocation",
                    TransferType = TransferTypes.AdminAllocation,
                    SparePartRequestItemId = null,
                    RequestedById = adminUserId
                };

                await _unitOfWork.Repository<PartMovementRequest>().AddAsync(movement);
                await _unitOfWork.CompleteAsync();

                // Auto-dispatch
                sourceStock.AvailableQuantity -= item.Quantity;
                sourceStock.ReservedQuantity += item.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(item.PartMasterId);
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    PartMasterId = item.PartMasterId,
                    Quantity = -item.Quantity,
                    DeltaQuantity = -item.Quantity,
                    Type = TransactionType.TransferOut,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Admin Allocation to Branch {dto.TargetBranchId} (Mov: {movement.Id})",
                    UnitCost = part?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                movement.Status = "DISPATCHED";
                movement.DispatchDate = DateTime.UtcNow;
                await _unitOfWork.Repository<PartMovementRequest>().UpdateAsync(movement);
                await _unitOfWork.CompleteAsync();

                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.TargetBranchId);

                transfers.Add(new TransferDto
                {
                    Id = movement.Id,
                    PartMasterId = item.PartMasterId,
                    PartNumber = part?.PartNumber ?? "",
                    PartName = part?.PartName ?? "",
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
            var movements = await _unitOfWork.Repository<PartMovementRequest>().GetAllAsync();
            return await MapTransfersAsync(movements);
        }

        public async Task<IEnumerable<TransferDto>> GetBranchTransfersAsync(int branchId)
        {
            var movements = await _unitOfWork.Repository<PartMovementRequest>()
                .GetAsync(m => m.TargetBranchId == branchId);
            return await MapTransfersAsync(movements);
        }

        public async Task<IEnumerable<StockTransaction>> GetBranchTransferHistoryAsync(int branchId)
        {
            return await _unitOfWork.Repository<StockTransaction>()
                .GetAsync(t => t.BranchId == branchId && t.Type == TransactionType.TransferIn);
        }

        private async Task<List<TransferDto>> MapTransfersAsync(IReadOnlyList<PartMovementRequest> movements)
        {
            var result = new List<TransferDto>();
            foreach (var m in movements.OrderByDescending(x => x.CreatedAt))
            {
                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(m.PartMasterId);
                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.TargetBranchId);

                result.Add(new TransferDto
                {
                    Id = m.Id,
                    PartMasterId = m.PartMasterId,
                    PartNumber = part?.PartNumber ?? "",
                    PartName = part?.PartName ?? "",
                    Quantity = m.Quantity,
                    SourceBranchName = sourceBranch?.Name ?? "",
                    TargetBranchName = targetBranch?.Name ?? "",
                    Status = m.Status,
                    TransferType = m.TransferType ?? TransferTypes.AdminAllocation,
                    SparePartRequestItemId = m.SparePartRequestItemId,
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
