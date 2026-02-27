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
    public class SparePartRequestService : ISparePartRequestService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public SparePartRequestService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        // ── Branch User Operations ──

        public async Task<SparePartRequestDto> CreateRequestAsync(int branchId, int userId, CreateSparePartRequestDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            var requestNumber = $"SPR-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";

            var request = new SparePartRequest
            {
                CompanyId = companyId,
                RequestNumber = requestNumber,
                BranchId = branchId,
                RequestedById = userId,
                Status = SparePartRequestStatuses.Draft,
                Priority = dto.Priority,
                Notes = dto.Notes
            };

            await _unitOfWork.Repository<SparePartRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            foreach (var itemDto in dto.Items)
            {
                var item = new SparePartRequestItem
                {
                    CompanyId = companyId,
                    SparePartRequestId = request.Id,
                    PartMasterId = itemDto.PartMasterId,
                    RequestedQuantity = itemDto.RequestedQuantity,
                    ApprovedQuantity = 0,
                    FulfilledQuantity = 0,
                    ItemStatus = SparePartRequestItemStatuses.Pending
                };
                await _unitOfWork.Repository<SparePartRequestItem>().AddAsync(item);
            }
            await _unitOfWork.CompleteAsync();

            return await GetRequestByIdAsync(request.Id) ?? throw new InvalidOperationException("Failed to create request");
        }

        public async Task<SparePartRequestDto?> UpdateRequestAsync(int requestId, int userId, UpdateSparePartRequestDto dto)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) return null;
            if (request.Status != SparePartRequestStatuses.Draft)
                throw new InvalidOperationException("Only draft requests can be edited.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only edit your own requests.");

            if (dto.Priority != null) request.Priority = dto.Priority;
            if (dto.Notes != null) request.Notes = dto.Notes;

            await _unitOfWork.Repository<SparePartRequest>().UpdateAsync(request);

            if (dto.Items != null)
            {
                // Remove existing items
                var existingItems = await _unitOfWork.Repository<SparePartRequestItem>()
                    .GetAsync(i => i.SparePartRequestId == requestId);
                foreach (var item in existingItems)
                    await _unitOfWork.Repository<SparePartRequestItem>().DeleteAsync(item);

                // Add new items
                var companyId = _tenantService.GetCompanyId() ?? 0;
                foreach (var itemDto in dto.Items)
                {
                    await _unitOfWork.Repository<SparePartRequestItem>().AddAsync(new SparePartRequestItem
                    {
                        CompanyId = companyId,
                        SparePartRequestId = requestId,
                        PartMasterId = itemDto.PartMasterId,
                        RequestedQuantity = itemDto.RequestedQuantity,
                        ItemStatus = SparePartRequestItemStatuses.Pending
                    });
                }
            }

            await _unitOfWork.CompleteAsync();
            return await GetRequestByIdAsync(requestId);
        }

        public async Task<bool> SubmitRequestAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) return false;
            if (request.Status != SparePartRequestStatuses.Draft)
                throw new InvalidOperationException("Only draft requests can be submitted.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only submit your own requests.");

            // Validate at least one item exists
            var items = await _unitOfWork.Repository<SparePartRequestItem>()
                .GetAsync(i => i.SparePartRequestId == requestId);
            if (!items.Any())
                throw new InvalidOperationException("Request must have at least one item.");

            request.Status = SparePartRequestStatuses.Submitted;
            await _unitOfWork.Repository<SparePartRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> CancelRequestAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) return false;
            if (request.Status != SparePartRequestStatuses.Draft && request.Status != SparePartRequestStatuses.Submitted)
                throw new InvalidOperationException("Only draft or submitted requests can be cancelled.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only cancel your own requests.");

            request.Status = SparePartRequestStatuses.Cancelled;
            await _unitOfWork.Repository<SparePartRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<SparePartRequestDto>> GetMyBranchRequestsAsync(int branchId)
        {
            var requests = await _unitOfWork.Repository<SparePartRequest>()
                .GetAsync(r => r.BranchId == branchId);
            var result = new List<SparePartRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<SparePartRequestDto?> GetRequestByIdAsync(int requestId)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) return null;
            return await MapToDto(request);
        }

        // ── Admin Operations ──

        public async Task<IEnumerable<SparePartRequestDto>> GetAllRequestsAsync(string? status = null, int? branchId = null)
        {
            var requests = await _unitOfWork.Repository<SparePartRequest>().GetAllAsync();

            var filtered = requests.AsEnumerable();
            if (!string.IsNullOrEmpty(status))
                filtered = filtered.Where(r => r.Status == status);
            if (branchId.HasValue)
                filtered = filtered.Where(r => r.BranchId == branchId.Value);

            var result = new List<SparePartRequestDto>();
            foreach (var r in filtered.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<SparePartRequestDto?> ReviewRequestAsync(int requestId, int adminUserId, ReviewSparePartRequestDto dto)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            if (request.Status != SparePartRequestStatuses.Submitted && request.Status != SparePartRequestStatuses.UnderReview)
                throw new InvalidOperationException("Only submitted requests can be reviewed.");

            var items = await _unitOfWork.Repository<SparePartRequestItem>()
                .GetAsync(i => i.SparePartRequestId == requestId);

            foreach (var reviewItem in dto.Items)
            {
                var item = items.FirstOrDefault(i => i.Id == reviewItem.ItemId);
                if (item == null) continue;

                item.ApprovedQuantity = reviewItem.ApprovedQuantity;
                item.AdminRemarks = reviewItem.AdminRemarks;

                if (dto.Decision == "REJECTED")
                    item.ItemStatus = SparePartRequestItemStatuses.Rejected;
                else if (reviewItem.ApprovedQuantity > 0)
                    item.ItemStatus = SparePartRequestItemStatuses.Approved;
                else
                    item.ItemStatus = SparePartRequestItemStatuses.Rejected;

                await _unitOfWork.Repository<SparePartRequestItem>().UpdateAsync(item);
            }

            request.ReviewedById = adminUserId;
            request.ReviewedAt = DateTime.UtcNow;
            request.ReviewRemarks = dto.ReviewRemarks;

            request.Status = dto.Decision switch
            {
                "APPROVED" => SparePartRequestStatuses.Approved,
                "PARTIALLY_APPROVED" => SparePartRequestStatuses.PartiallyApproved,
                "REJECTED" => SparePartRequestStatuses.Rejected,
                _ => request.Status
            };

            await _unitOfWork.Repository<SparePartRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return await GetRequestByIdAsync(requestId);
        }

        public async Task<List<TransferDto>> FulfillRequestAsync(int requestId, int adminUserId, FulfillRequestDto dto)
        {
            var request = await _unitOfWork.Repository<SparePartRequest>().GetByIdAsync(requestId);
            if (request == null) throw new InvalidOperationException("Request not found.");

            if (request.Status != SparePartRequestStatuses.Approved &&
                request.Status != SparePartRequestStatuses.PartiallyApproved &&
                request.Status != SparePartRequestStatuses.PartiallyFulfilled)
                throw new InvalidOperationException("Request must be approved before fulfillment.");

            var companyId = _tenantService.GetCompanyId() ?? 0;
            var transfers = new List<TransferDto>();

            foreach (var fulfillItem in dto.Items)
            {
                var item = await _unitOfWork.Repository<SparePartRequestItem>().GetByIdAsync(fulfillItem.ItemId);
                if (item == null) continue;

                var remainingToFulfill = item.ApprovedQuantity - item.FulfilledQuantity;
                if (fulfillItem.Quantity > remainingToFulfill)
                    throw new InvalidOperationException($"Cannot fulfill more than remaining approved quantity ({remainingToFulfill}) for item {item.Id}.");

                // Validate source stock
                var sourceStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.PartMasterId == item.PartMasterId && s.BranchId == dto.SourceBranchId);
                var sourceStock = sourceStocks.FirstOrDefault();
                if (sourceStock == null || sourceStock.AvailableQuantity < fulfillItem.Quantity)
                    throw new InvalidOperationException($"Insufficient stock at source branch for part {item.PartMasterId}.");

                // Create PartMovementRequest
                var movement = new PartMovementRequest
                {
                    CompanyId = companyId,
                    PartMasterId = item.PartMasterId,
                    Quantity = fulfillItem.Quantity,
                    SourceBranchId = dto.SourceBranchId,
                    TargetBranchId = request.BranchId,
                    Status = "APPROVED",
                    Reason = $"Fulfillment of {request.RequestNumber}",
                    TransferType = TransferTypes.BranchRequest,
                    SparePartRequestItemId = item.Id,
                    RequestedById = adminUserId
                };

                await _unitOfWork.Repository<PartMovementRequest>().AddAsync(movement);
                await _unitOfWork.CompleteAsync();

                // Dispatch immediately: deduct from source
                sourceStock.AvailableQuantity -= fulfillItem.Quantity;
                sourceStock.ReservedQuantity += fulfillItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(item.PartMasterId);

                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    PartMasterId = item.PartMasterId,
                    Quantity = -fulfillItem.Quantity,
                    DeltaQuantity = -fulfillItem.Quantity,
                    Type = TransactionType.TransferOut,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Dispatched to Branch {request.BranchId} (SPR: {request.RequestNumber}, Item: {item.Id})",
                    UnitCost = part?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                movement.Status = "DELIVERED";
                movement.DispatchDate = DateTime.UtcNow;
                movement.ReceivedDate = DateTime.UtcNow;
                await _unitOfWork.Repository<PartMovementRequest>().UpdateAsync(movement);

                // Release reserved quantity from source
                sourceStock.ReservedQuantity -= fulfillItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                // Add stock to target branch
                var targetStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.PartMasterId == item.PartMasterId && s.BranchId == request.BranchId);
                var targetStock = targetStocks.FirstOrDefault();

                if (targetStock != null)
                {
                    targetStock.AvailableQuantity += fulfillItem.Quantity;
                    await _unitOfWork.Repository<BranchStock>().UpdateAsync(targetStock);
                }
                else
                {
                    targetStock = new BranchStock
                    {
                        CompanyId = companyId,
                        PartMasterId = item.PartMasterId,
                        BranchId = request.BranchId,
                        AvailableQuantity = fulfillItem.Quantity,
                        MinimumStockLevel = part?.MinimumStockLevel ?? 0,
                        CreatedAt = DateTime.UtcNow,
                        RowVersion = new byte[8]
                    };
                    await _unitOfWork.Repository<BranchStock>().AddAsync(targetStock);
                }

                // Record TransferIn transaction for target branch
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = request.BranchId,
                    PartMasterId = item.PartMasterId,
                    Quantity = fulfillItem.Quantity,
                    DeltaQuantity = fulfillItem.Quantity,
                    Type = TransactionType.TransferIn,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Received from Branch {dto.SourceBranchId} (SPR: {request.RequestNumber}, Item: {item.Id})",
                    UnitCost = part?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // Update fulfilled quantity
                item.FulfilledQuantity += fulfillItem.Quantity;
                if (item.FulfilledQuantity >= item.ApprovedQuantity)
                    item.ItemStatus = SparePartRequestItemStatuses.Fulfilled;
                else
                    item.ItemStatus = SparePartRequestItemStatuses.PartiallyFulfilled;
                await _unitOfWork.Repository<SparePartRequestItem>().UpdateAsync(item);

                await _unitOfWork.CompleteAsync();

                // Resolve branch names for DTO
                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(request.BranchId);

                transfers.Add(new TransferDto
                {
                    Id = movement.Id,
                    PartMasterId = item.PartMasterId,
                    PartNumber = part?.PartNumber ?? "",
                    PartName = part?.PartName ?? "",
                    Quantity = fulfillItem.Quantity,
                    SourceBranchName = sourceBranch?.Name ?? "",
                    TargetBranchName = targetBranch?.Name ?? "",
                    Status = movement.Status,
                    TransferType = movement.TransferType,
                    SparePartRequestItemId = item.Id,
                    Reason = movement.Reason,
                    DispatchDate = movement.DispatchDate,
                    CreatedAt = movement.CreatedAt
                });
            }

            // Update overall request status
            var allItems = await _unitOfWork.Repository<SparePartRequestItem>()
                .GetAsync(i => i.SparePartRequestId == requestId);
            var allFulfilled = allItems.All(i => i.ItemStatus == SparePartRequestItemStatuses.Fulfilled || i.ItemStatus == SparePartRequestItemStatuses.Rejected);
            var anyFulfilled = allItems.Any(i => i.FulfilledQuantity > 0);

            if (allFulfilled)
                request.Status = SparePartRequestStatuses.Fulfilled;
            else if (anyFulfilled)
                request.Status = SparePartRequestStatuses.PartiallyFulfilled;

            await _unitOfWork.Repository<SparePartRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return transfers;
        }

        // ── Mapping ──

        private async Task<SparePartRequestDto> MapToDto(SparePartRequest request)
        {
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(request.BranchId);
            var requestedBy = await _unitOfWork.Repository<User>().GetByIdAsync(request.RequestedById);

            string? reviewedByName = null;
            if (request.ReviewedById.HasValue)
            {
                var reviewer = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == request.ReviewedById.Value, true)).FirstOrDefault();
                reviewedByName = reviewer?.Username;
            }

            var items = await _unitOfWork.Repository<SparePartRequestItem>()
                .GetAsync(i => i.SparePartRequestId == request.Id);

            var itemDtos = new List<SparePartRequestItemDto>();
            foreach (var item in items)
            {
                var part = await _unitOfWork.Repository<PartMaster>().GetByIdAsync(item.PartMasterId);
                itemDtos.Add(new SparePartRequestItemDto
                {
                    Id = item.Id,
                    PartMasterId = item.PartMasterId,
                    PartNumber = part?.PartNumber ?? "",
                    PartName = part?.PartName ?? "",
                    RequestedQuantity = item.RequestedQuantity,
                    ApprovedQuantity = item.ApprovedQuantity,
                    FulfilledQuantity = item.FulfilledQuantity,
                    ItemStatus = item.ItemStatus,
                    AdminRemarks = item.AdminRemarks
                });
            }

            return new SparePartRequestDto
            {
                Id = request.Id,
                RequestNumber = request.RequestNumber,
                BranchId = request.BranchId,
                BranchName = branch?.Name ?? "",
                RequestedByName = requestedBy?.Username ?? "",
                Status = request.Status,
                Priority = request.Priority,
                Notes = request.Notes,
                ReviewRemarks = request.ReviewRemarks,
                ReviewedByName = reviewedByName,
                ReviewedAt = request.ReviewedAt,
                CreatedAt = request.CreatedAt,
                Items = itemDtos
            };
        }
    }
}
