using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
    }
}
