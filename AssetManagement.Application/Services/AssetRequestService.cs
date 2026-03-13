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
    public class AssetRequestService : IAssetRequestService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public AssetRequestService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        // ── Branch User Operations ──

        public async Task<AssetRequestDto> CreateRequestAsync(int branchId, int userId, CreateAssetRequestDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            var requestNumber = $"SPR-{Guid.NewGuid().ToString().Substring(0, 6).ToUpper()}";

            var request = new AssetRequest
            {
                CompanyId = companyId,
                RequestNumber = requestNumber,
                BranchId = branchId,
                RequestedById = userId,
                Status = AssetRequestStatuses.Draft,
                Priority = dto.Priority,
                Notes = dto.Notes
            };

            await _unitOfWork.Repository<AssetRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            foreach (var itemDto in dto.Items)
            {
                var item = new AssetRequestItem
                {
                    CompanyId = companyId,
                    AssetRequestId = request.Id,
                    AssetMasterId = itemDto.AssetMasterId,
                    RequestedQuantity = itemDto.RequestedQuantity,
                    ApprovedQuantity = 0,
                    FulfilledQuantity = 0,
                    ItemStatus = AssetRequestItemStatuses.Pending
                };
                await _unitOfWork.Repository<AssetRequestItem>().AddAsync(item);
            }
            await _unitOfWork.CompleteAsync();

            return await GetRequestByIdAsync(request.Id) ?? throw new InvalidOperationException("Failed to create request");
        }

        public async Task<AssetRequestDto?> UpdateRequestAsync(int requestId, int userId, UpdateAssetRequestDto dto)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) return null;
            if (request.Status != AssetRequestStatuses.Draft)
                throw new InvalidOperationException("Only draft requests can be edited.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only edit your own requests.");

            if (dto.Priority != null) request.Priority = dto.Priority;
            if (dto.Notes != null) request.Notes = dto.Notes;

            await _unitOfWork.Repository<AssetRequest>().UpdateAsync(request);

            if (dto.Items != null)
            {
                // Remove existing items
                var existingItems = await _unitOfWork.Repository<AssetRequestItem>()
                    .GetAsync(i => i.AssetRequestId == requestId);
                foreach (var item in existingItems)
                    await _unitOfWork.Repository<AssetRequestItem>().DeleteAsync(item);

                // Add new items
                var companyId = _tenantService.GetCompanyId() ?? 0;
                foreach (var itemDto in dto.Items)
                {
                    await _unitOfWork.Repository<AssetRequestItem>().AddAsync(new AssetRequestItem
                    {
                        CompanyId = companyId,
                        AssetRequestId = requestId,
                        AssetMasterId = itemDto.AssetMasterId,
                        RequestedQuantity = itemDto.RequestedQuantity,
                        ItemStatus = AssetRequestItemStatuses.Pending
                    });
                }
            }

            await _unitOfWork.CompleteAsync();
            return await GetRequestByIdAsync(requestId);
        }

        public async Task<bool> SubmitRequestAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) return false;
            if (request.Status != AssetRequestStatuses.Draft)
                throw new InvalidOperationException("Only draft requests can be submitted.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only submit your own requests.");

            // Validate at least one item exists
            var items = await _unitOfWork.Repository<AssetRequestItem>()
                .GetAsync(i => i.AssetRequestId == requestId);
            if (!items.Any())
                throw new InvalidOperationException("Request must have at least one item.");

            request.Status = AssetRequestStatuses.Submitted;
            await _unitOfWork.Repository<AssetRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<bool> CancelRequestAsync(int requestId, int userId)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) return false;
            if (request.Status != AssetRequestStatuses.Draft && request.Status != AssetRequestStatuses.Submitted)
                throw new InvalidOperationException("Only draft or submitted requests can be cancelled.");
            if (request.RequestedById != userId)
                throw new InvalidOperationException("You can only cancel your own requests.");

            request.Status = AssetRequestStatuses.Cancelled;
            await _unitOfWork.Repository<AssetRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<AssetRequestDto>> GetMyBranchRequestsAsync(int branchId)
        {
            var requests = await _unitOfWork.Repository<AssetRequest>()
                .GetAsync(r => r.BranchId == branchId);
            var result = new List<AssetRequestDto>();
            foreach (var r in requests.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<AssetRequestDto?> GetRequestByIdAsync(int requestId)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) return null;
            return await MapToDto(request);
        }

        // ── Admin Operations ──

        public async Task<IEnumerable<AssetRequestDto>> GetAllRequestsAsync(string? status = null, int? branchId = null)
        {
            var requests = await _unitOfWork.Repository<AssetRequest>().GetAllAsync();

            var filtered = requests.AsEnumerable();
            if (!string.IsNullOrEmpty(status))
                filtered = filtered.Where(r => r.Status == status);
            if (branchId.HasValue)
                filtered = filtered.Where(r => r.BranchId == branchId.Value);

            var result = new List<AssetRequestDto>();
            foreach (var r in filtered.OrderByDescending(r => r.CreatedAt))
                result.Add(await MapToDto(r));
            return result;
        }

        public async Task<AssetRequestDto?> ReviewRequestAsync(int requestId, int adminUserId, ReviewAssetRequestDto dto)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) return null;

            if (request.Status != AssetRequestStatuses.Submitted && request.Status != AssetRequestStatuses.UnderReview)
                throw new InvalidOperationException("Only submitted requests can be reviewed.");

            var items = await _unitOfWork.Repository<AssetRequestItem>()
                .GetAsync(i => i.AssetRequestId == requestId);

            foreach (var reviewItem in dto.Items)
            {
                var item = items.FirstOrDefault(i => i.Id == reviewItem.ItemId);
                if (item == null) continue;

                item.ApprovedQuantity = reviewItem.ApprovedQuantity;
                item.AdminRemarks = reviewItem.AdminRemarks;

                if (dto.Decision == "REJECTED")
                    item.ItemStatus = AssetRequestItemStatuses.Rejected;
                else if (reviewItem.ApprovedQuantity > 0)
                    item.ItemStatus = AssetRequestItemStatuses.Approved;
                else
                    item.ItemStatus = AssetRequestItemStatuses.Rejected;

                await _unitOfWork.Repository<AssetRequestItem>().UpdateAsync(item);
            }

            request.ReviewedById = adminUserId;
            request.ReviewedAt = DateTime.UtcNow;
            request.ReviewRemarks = dto.ReviewRemarks;

            request.Status = dto.Decision switch
            {
                "APPROVED" => AssetRequestStatuses.Approved,
                "PARTIALLY_APPROVED" => AssetRequestStatuses.PartiallyApproved,
                "REJECTED" => AssetRequestStatuses.Rejected,
                _ => request.Status
            };

            await _unitOfWork.Repository<AssetRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return await GetRequestByIdAsync(requestId);
        }

        public async Task<List<TransferDto>> FulfillRequestAsync(int requestId, int adminUserId, FulfillRequestDto dto)
        {
            var request = await _unitOfWork.Repository<AssetRequest>().GetByIdAsync(requestId);
            if (request == null) throw new InvalidOperationException("Request not found.");

            if (request.Status != AssetRequestStatuses.Approved &&
                request.Status != AssetRequestStatuses.PartiallyApproved &&
                request.Status != AssetRequestStatuses.PartiallyFulfilled)
                throw new InvalidOperationException("Request must be approved before fulfillment.");

            var companyId = _tenantService.GetCompanyId() ?? 0;
            var transfers = new List<TransferDto>();

            foreach (var fulfillItem in dto.Items)
            {
                var item = await _unitOfWork.Repository<AssetRequestItem>().GetByIdAsync(fulfillItem.ItemId);
                if (item == null) continue;

                var remainingToFulfill = item.ApprovedQuantity - item.FulfilledQuantity;
                if (fulfillItem.Quantity > remainingToFulfill)
                    throw new InvalidOperationException($"Cannot fulfill more than remaining approved quantity ({remainingToFulfill}) for item {item.Id}.");

                // Validate source stock
                var sourceStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.AssetMasterId == item.AssetMasterId && s.BranchId == dto.SourceBranchId);
                var sourceStock = sourceStocks.FirstOrDefault();
                if (sourceStock == null || sourceStock.AvailableQuantity < fulfillItem.Quantity)
                    throw new InvalidOperationException($"Insufficient stock at source branch for asset {item.AssetMasterId}.");

                // Create AssetMovementRequest
                var movement = new AssetMovementRequest
                {
                    CompanyId = companyId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = fulfillItem.Quantity,
                    SourceBranchId = dto.SourceBranchId,
                    TargetBranchId = request.BranchId,
                    Status = "APPROVED",
                    Reason = $"Fulfillment of {request.RequestNumber}",
                    TransferType = TransferTypes.BranchRequest,
                    AssetRequestItemId = item.Id,
                    RequestedById = adminUserId
                };

                await _unitOfWork.Repository<AssetMovementRequest>().AddAsync(movement);

                // Handle Serialized AssetUnits
                if (fulfillItem.AssetUnitIds != null && fulfillItem.AssetUnitIds.Any())
                {
                    var units = await _unitOfWork.Repository<AssetUnit>()
                        .GetAsync(u => fulfillItem.AssetUnitIds.Contains(u.Id) && u.BranchId == dto.SourceBranchId);

                    foreach (var unit in units)
                    {
                        unit.BranchId = request.BranchId;
                        unit.Status = "Transferred";
                        movement.AssetUnits.Add(unit);
                        await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                        // Sync legacy Asset record if it exists
                        var legacyAssets = await _unitOfWork.Repository<Asset>()
                            .GetAsync(la => la.SerialNumber == unit.SerialNumber && la.AssetMasterId == unit.AssetMasterId);
                        var legacyAsset = legacyAssets.FirstOrDefault();
                        if (legacyAsset != null)
                        {
                            legacyAsset.CurrentLocationId = request.BranchId;
                            legacyAsset.CurrentLocationType = AssetLocationType.Branch;
                            legacyAsset.Status = AssetStatus.Transferred;
                            await _unitOfWork.Repository<Asset>().UpdateAsync(legacyAsset);
                        }
                    }
                }

                await _unitOfWork.CompleteAsync();

                // Dispatch immediately: deduct from source
                sourceStock.AvailableQuantity -= fulfillItem.Quantity;
                sourceStock.ReservedQuantity += fulfillItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);

                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.SourceBranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = -fulfillItem.Quantity,
                    DeltaQuantity = -fulfillItem.Quantity,
                    Type = TransactionType.Sale,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Fulfilled to Branch {request.BranchId} (SPR: {request.RequestNumber}, Item: {item.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = asset?.SellingPrice ?? 0,
                    CreatedById = adminUserId
                });

                movement.Status = "DELIVERED";
                movement.DispatchDate = DateTime.UtcNow;
                movement.ReceivedDate = DateTime.UtcNow;
                await _unitOfWork.Repository<AssetMovementRequest>().UpdateAsync(movement);

                // Release reserved quantity from source
                sourceStock.ReservedQuantity -= fulfillItem.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                // Add stock to target branch
                var targetStocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.AssetMasterId == item.AssetMasterId && s.BranchId == request.BranchId);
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
                        AssetMasterId = item.AssetMasterId,
                        BranchId = request.BranchId,
                        AvailableQuantity = fulfillItem.Quantity,
                        MinimumStockLevel = asset?.MinimumStockLevel ?? 0,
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
                    AssetMasterId = item.AssetMasterId,
                    Quantity = fulfillItem.Quantity,
                    DeltaQuantity = fulfillItem.Quantity,
                    Type = TransactionType.TransferIn,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Received from Branch {dto.SourceBranchId} (SPR: {request.RequestNumber}, Item: {item.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // Update fulfilled quantity
                item.FulfilledQuantity += fulfillItem.Quantity;
                if (item.FulfilledQuantity >= item.ApprovedQuantity)
                    item.ItemStatus = AssetRequestItemStatuses.Fulfilled;
                else
                    item.ItemStatus = AssetRequestItemStatuses.PartiallyFulfilled;
                await _unitOfWork.Repository<AssetRequestItem>().UpdateAsync(item);

                await _unitOfWork.CompleteAsync();

                // Resolve branch names for DTO
                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(dto.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(request.BranchId);

                transfers.Add(new TransferDto
                {
                    Id = movement.Id,
                    AssetMasterId = item.AssetMasterId,
                    AssetNumber = asset?.AssetNumber ?? "",
                    AssetName = asset?.AssetName ?? "",
                    Quantity = fulfillItem.Quantity,
                    SourceBranchName = sourceBranch?.Name ?? "",
                    TargetBranchName = targetBranch?.Name ?? "",
                    Status = movement.Status,
                    TransferType = movement.TransferType,
                    AssetRequestItemId = item.Id,
                    Reason = movement.Reason,
                    DispatchDate = movement.DispatchDate,
                    CreatedAt = movement.CreatedAt
                });
            }

            // Update overall request status
            var allItems = await _unitOfWork.Repository<AssetRequestItem>()
                .GetAsync(i => i.AssetRequestId == requestId);
            var allFulfilled = allItems.All(i => i.ItemStatus == AssetRequestItemStatuses.Fulfilled || i.ItemStatus == AssetRequestItemStatuses.Rejected);
            var anyFulfilled = allItems.Any(i => i.FulfilledQuantity > 0);

            if (allFulfilled)
                request.Status = AssetRequestStatuses.Fulfilled;
            else if (anyFulfilled)
                request.Status = AssetRequestStatuses.PartiallyFulfilled;

            await _unitOfWork.Repository<AssetRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return transfers;
        }

        // ── Mapping ──

        private async Task<AssetRequestDto> MapToDto(AssetRequest request)
        {
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(request.BranchId);
            var requestedBy = await _unitOfWork.Repository<User>().GetByIdAsync(request.RequestedById);

            string? reviewedByName = null;
            if (request.ReviewedById.HasValue)
            {
                var reviewer = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == request.ReviewedById.Value, true)).FirstOrDefault();
                reviewedByName = reviewer?.Username;
            }

            var items = await _unitOfWork.Repository<AssetRequestItem>()
                .GetAsync(i => i.AssetRequestId == request.Id);

            var itemDtos = new List<AssetRequestItemDto>();
            foreach (var item in items)
            {
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
                
                // Lookup movement and its transfer images
                var movements = await _unitOfWork.Repository<AssetMovementRequest>()
                    .GetAsync(m => m.AssetRequestItemId == item.Id, false, "TransferImages");
                var movement = movements.FirstOrDefault();

                var imageDtos = movement?.TransferImages?.Select(i => new TransferImageDto
                {
                    Id = i.Id,
                    AssetMovementRequestId = i.AssetMovementRequestId,
                    AssetUnitId = i.AssetUnitId,
                    ImageUrl = i.ImageUrl,
                    Caption = i.Caption,
                    UploadedAt = i.UploadedAt
                }).ToList() ?? new List<TransferImageDto>();

                itemDtos.Add(new AssetRequestItemDto
                {
                    Id = item.Id,
                    AssetMasterId = item.AssetMasterId,
                    AssetNumber = asset?.AssetNumber ?? "",
                    AssetName = asset?.AssetName ?? "",
                    RequestedQuantity = item.RequestedQuantity,
                    ApprovedQuantity = item.ApprovedQuantity,
                    FulfilledQuantity = item.FulfilledQuantity,
                    ItemStatus = item.ItemStatus,
                    AdminRemarks = item.AdminRemarks,
                    SellingPrice = asset?.SellingPrice ?? 0,
                    TransferImages = imageDtos
                });
            }

            return new AssetRequestDto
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
