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

                // Handle Serialized AssetUnits
                if (item.AssetUnitIds != null && item.AssetUnitIds.Any())
                {
                    var units = await _unitOfWork.Repository<AssetUnit>()
                        .GetAsync(u => item.AssetUnitIds.Contains(u.Id) && u.BranchId == dto.SourceBranchId);
                    
                    if (units.Count != item.AssetUnitIds.Count)
                        throw new InvalidOperationException($"One or more specific units for asset {item.AssetMasterId} not available at source branch.");

                    foreach (var unit in units)
                    {
                        unit.BranchId = dto.TargetBranchId;
                        unit.Status = "Assigned";
                        movement.AssetUnits.Add(unit);
                        await _unitOfWork.Repository<AssetUnit>().UpdateAsync(unit);

                        // Log lifecycle event for transfer
                        await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                        {
                            CompanyId = companyId,
                            AssetUnitId = unit.Id,
                            EventType = "Transferred",
                            Description = $"Transferred to Branch {dto.TargetBranchId}. Reason: {dto.Remarks ?? "Admin Allocation"}",
                            BranchId = dto.TargetBranchId,
                            PerformedById = adminUserId
                        });

                        // Sync legacy Asset record if it exists
                        var legacyAssets = await _unitOfWork.Repository<Asset>()
                            .GetAsync(la => la.SerialNumber == unit.SerialNumber && la.AssetMasterId == unit.AssetMasterId);
                        var legacyAsset = legacyAssets.FirstOrDefault();
                        if (legacyAsset != null)
                        {
                            legacyAsset.CurrentLocationId = dto.TargetBranchId;
                            legacyAsset.CurrentLocationType = AssetLocationType.Branch;
                            legacyAsset.Status = AssetStatus.Transferred;
                            await _unitOfWork.Repository<Asset>().UpdateAsync(legacyAsset);
                        }
                    }
                }

                await _unitOfWork.CompleteAsync();

                // 1. Immediate Move: Decrement Source, Increment Target
                sourceStock.AvailableQuantity -= item.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(sourceStock);

                var targetStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == item.AssetMasterId && s.BranchId == dto.TargetBranchId);
                var targetStock = targetStocks.FirstOrDefault();

                if (targetStock == null)
                {
                    targetStock = new BranchStock
                    {
                        CompanyId = companyId,
                        AssetMasterId = item.AssetMasterId,
                        BranchId = dto.TargetBranchId,
                        AvailableQuantity = item.Quantity,
                        MinimumStockLevel = 5,
                        RowVersion = new byte[0]
                    };
                    await _unitOfWork.Repository<BranchStock>().AddAsync(targetStock);
                }
                else
                {
                    targetStock.AvailableQuantity += item.Quantity;
                    await _unitOfWork.Repository<BranchStock>().UpdateAsync(targetStock);
                }

                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
                
                // 2. Audit Source Out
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

                // 3. Audit Target In
                await _unitOfWork.Repository<StockTransaction>().AddAsync(new StockTransaction
                {
                    CompanyId = companyId,
                    BranchId = dto.TargetBranchId,
                    AssetMasterId = item.AssetMasterId,
                    Quantity = item.Quantity,
                    DeltaQuantity = item.Quantity,
                    Type = TransactionType.TransferIn,
                    TransactionDate = DateTime.UtcNow,
                    Remarks = $"Received from admin allocation from Branch {dto.SourceBranchId} (Mov: {movement.Id})",
                    UnitCost = asset?.WeightedAverageCost ?? 0,
                    UnitPrice = 0,
                    CreatedById = adminUserId
                });

                // 4. Set Status to RECEIVED immediately
                movement.Status = "RECEIVED";
                movement.DispatchDate = DateTime.UtcNow;
                movement.ReceivedDate = DateTime.UtcNow;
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

        public async Task<IEnumerable<TransferDto>> GetBranchTransferHistoryAsync(int branchId)
        {
            var movements = await _unitOfWork.Repository<AssetMovementRequest>()
                .GetAsync(m => m.TargetBranchId == branchId && (m.Status == "RECEIVED" || m.Status == "DELIVERED"));
            return await MapTransfersAsync(movements);
        }

        private async Task<List<TransferDto>> MapTransfersAsync(IReadOnlyList<AssetMovementRequest> movements)
        {
            var result = new List<TransferDto>();
            foreach (var m in movements.OrderByDescending(x => x.CreatedAt))
            {
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(m.AssetMasterId);
                var sourceBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.SourceBranchId);
                var targetBranch = await _unitOfWork.Repository<Branch>().GetByIdAsync(m.TargetBranchId);

                // Load transfer images
                var images = await _unitOfWork.Repository<AssetTransferImage>()
                    .GetAsync(i => i.AssetMovementRequestId == m.Id);
                var imageDtos = images.Select(i => new TransferImageDto
                {
                    Id = i.Id,
                    AssetMovementRequestId = i.AssetMovementRequestId,
                    AssetUnitId = i.AssetUnitId,
                    ImageUrl = i.ImageUrl,
                    Caption = i.Caption,
                    UploadedAt = i.UploadedAt
                }).ToList();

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
                    CreatedAt = m.CreatedAt,
                    Images = imageDtos
                });
            }
            return result;
        }

        public async Task<List<TransferImageDto>> SaveTransferImagesAsync(int transferId, List<string> imageUrls, int uploadedById, int? assetUnitId = null)
        {
            var transfer = await _unitOfWork.Repository<AssetMovementRequest>().GetByIdAsync(transferId);
            if (transfer == null)
                throw new InvalidOperationException($"Transfer {transferId} not found.");

            // Enforce max 5 images per unit (or per transfer if no unit)
            var existingImages = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.AssetMovementRequestId == transferId && i.AssetUnitId == assetUnitId);
            int remaining = 5 - existingImages.Count;
            if (remaining <= 0)
                throw new InvalidOperationException(assetUnitId.HasValue 
                    ? $"Maximum of 5 images already uploaded for unit {assetUnitId}." 
                    : "Maximum of 5 images already uploaded for this transfer.");

            var toSave = imageUrls.Take(remaining).ToList();
            var saved = new List<AssetTransferImage>();

            foreach (var url in toSave)
            {
                var img = new AssetTransferImage
                {
                    CompanyId = transfer.CompanyId,
                    AssetMovementRequestId = transferId,
                    AssetUnitId = assetUnitId,
                    ImageUrl = url,
                    UploadedById = uploadedById,
                    UploadedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<AssetTransferImage>().AddAsync(img);
                saved.Add(img);
            }
            await _unitOfWork.CompleteAsync();

            return saved.Select(i => new TransferImageDto
            {
                Id = i.Id,
                AssetMovementRequestId = i.AssetMovementRequestId,
                AssetUnitId = i.AssetUnitId,
                ImageUrl = i.ImageUrl,
                Caption = i.Caption,
                UploadedAt = i.UploadedAt
            }).ToList();
        }

        public async Task<List<TransferImageDto>> GetTransferImagesAsync(int transferId)
        {
            var images = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.AssetMovementRequestId == transferId);
            return images
                .OrderBy(i => i.UploadedAt)
                .Select(i => new TransferImageDto
                {
                    Id = i.Id,
                    AssetMovementRequestId = i.AssetMovementRequestId,
                    ImageUrl = i.ImageUrl,
                    Caption = i.Caption,
                    UploadedAt = i.UploadedAt
                }).ToList();
        }

        public async Task<List<TransferImageDto>> SaveAssetUnitImagesAsync(int assetUnitId, List<string> imageUrls, int uploadedById)
        {
            var unit = await _unitOfWork.Repository<AssetUnit>().GetByIdAsync(assetUnitId);
            if (unit == null) throw new InvalidOperationException($"Asset unit {assetUnitId} not found.");

            var existing = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.AssetUnitId == assetUnitId && i.AssetMovementRequestId == null);
            int remaining = 5 - existing.Count;
            if (remaining <= 0)
                throw new InvalidOperationException("Maximum of 5 images already uploaded for this unit.");

            var saved = new List<AssetTransferImage>();
            foreach (var url in imageUrls.Take(remaining))
            {
                var img = new AssetTransferImage
                {
                    CompanyId = unit.CompanyId,
                    AssetMovementRequestId = null,
                    AssetUnitId = assetUnitId,
                    ImageUrl = url,
                    UploadedById = uploadedById,
                    UploadedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<AssetTransferImage>().AddAsync(img);
                saved.Add(img);
            }
            await _unitOfWork.CompleteAsync();

            return saved.Select(i => new TransferImageDto
            {
                Id = i.Id,
                AssetMovementRequestId = null,
                AssetUnitId = i.AssetUnitId,
                ImageUrl = i.ImageUrl,
                UploadedAt = i.UploadedAt
            }).ToList();
        }

        public async Task<List<TransferImageDto>> GetAssetUnitImagesAsync(int assetUnitId)
        {
            var images = await _unitOfWork.Repository<AssetTransferImage>()
                .GetAsync(i => i.AssetUnitId == assetUnitId);
            return images.OrderBy(i => i.UploadedAt).Select(i => new TransferImageDto
            {
                Id = i.Id,
                AssetMovementRequestId = i.AssetMovementRequestId,
                AssetUnitId = i.AssetUnitId,
                ImageUrl = i.ImageUrl,
                Caption = i.Caption,
                UploadedAt = i.UploadedAt
            }).ToList();
        }

        public async Task<List<InsuranceExpiryAlertDto>> GetInsuranceExpiryAlertsAsync()
        {
            var today = DateTime.UtcNow.Date;

            // Get access scope
            var userScope = _tenantService.GetUserScope();
            var targetId = _tenantService.GetScopeTargetId();

            // Get assets at Branch locations (i.e., transferred to a branch)
            var assetsAtBranch = await _unitOfWork.Repository<AssetUnit>()
                .GetAsync(a => a.InsuranceEndDate != null, false, "AssetMaster,Branch");

            // Get all branches – exclude "MainBranch" / "Warehouse" typed ones
            var allBranches = await _unitOfWork.Repository<Branch>().GetAllAsync();
            var subBranchIds = allBranches
                .Where(b => b.OrganizationType == null
                         || (!b.OrganizationType.Equals("MainBranch", StringComparison.OrdinalIgnoreCase)
                          && !b.OrganizationType.Equals("Warehouse", StringComparison.OrdinalIgnoreCase)
                          && !b.OrganizationType.Equals("Main", StringComparison.OrdinalIgnoreCase)))
                .Select(b => b.Id)
                .ToHashSet();

            // If user is restricting access to a specific branch, apply this filter.
            if (userScope == "BRANCH" && targetId.HasValue)
            {
                subBranchIds.IntersectWith(new[] { targetId.Value });
            }

            var result = new List<InsuranceExpiryAlertDto>();

            foreach (var asset in assetsAtBranch)
            {
                // Only include assets that are at an allowed sub-branch (not main warehouse, intersecting with scope)
                if (!subBranchIds.Contains(asset.BranchId)) continue;

                var expiryDate = asset.InsuranceEndDate!.Value.Date;
                var remaining = (expiryDate - today).Days;

                result.Add(new InsuranceExpiryAlertDto
                {
                    AssetId = asset.Id,
                    AssetCode = $"AST-{asset.Id:D6}", // Fallback since AssetUnit doesn't have AssetCode
                    SerialNumber = asset.SerialNumber,
                    AssetName = asset.AssetMaster?.AssetName ?? "Unknown",
                    SubBranchName = asset.Branch?.Name ?? $"Branch #{asset.BranchId}",
                    InsuranceEndDate = asset.InsuranceEndDate!.Value,
                    RemainingDays = remaining,
                    InsuranceProvider = "Individual Policy", // Fallback
                    InsurancePolicyNumber = asset.InsurancePolicyNumber
                });
            }

            // Sort by most urgent first
            return result.OrderBy(r => r.RemainingDays).ToList();
        }
    }
}
