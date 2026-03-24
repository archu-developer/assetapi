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
    public class ProcurementService : IProcurementService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public ProcurementService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<ProcurementRequest> CreateRequestAsync(CreateProcurementRequestDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? 1;
            var userId = int.TryParse(_tenantService.GetUserId(), out int uid) ? uid : 1;

            var request = new ProcurementRequest
            {
                CompanyId = companyId,
                AssetMasterId = dto.AssetMasterId,
                ItemDescription = dto.ItemDescription,
                Quantity = dto.Quantity,
                EstimatedCost = dto.EstimatedCost * dto.Quantity, // Total valuation for approval rules
                DepartmentId = dto.DepartmentId > 0 ? dto.DepartmentId : null,
                RequestedById = userId,
                RequestNumber = $"REQ-{Guid.NewGuid().ToString().ToUpper().Substring(0, 6)}",
                Status = "PENDING",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8]
            };


            // Temporarily disabled: ApprovalRule table not yet migrated
            // var rules = await _unitOfWork.Repository<ApprovalRule>().GetAsync(r => r.IsActive);
            // var applicableRules = rules
            //     .Where(r => request.EstimatedCost >= r.MinAmount && request.EstimatedCost <= r.MaxAmount)
            //     .OrderBy(r => r.SequenceOrder)
            //     .ToList();

            // Use default approval stage with current user as approver
            request.ApprovalStages = new List<ApprovalStage>
            {
                new ApprovalStage 
                { 
                    CompanyId = companyId, 
                    StageName = "Manager Review", 
                    Decision = "PENDING", 
                    ApproverId = userId  // Use logged-in user to avoid FK constraint error
                }
            };

            // if (!applicableRules.Any())
            // {
            //     request.ApprovalStages = new List<ApprovalStage>
            //     {
            //         new ApprovalStage { CompanyId = companyId, StageName = "Manager Review", Decision = "PENDING", ApproverId = 1 }
            //     };
            // }
            // else
            // {
            //     request.ApprovalStages = applicableRules.Select(rule => new ApprovalStage
            //     {
            //         CompanyId = companyId,
            //         StageName = rule.RuleName,
            //         Decision = "PENDING",
            //         ApproverId = 1 
            //     }).ToList();
            // }


            await _unitOfWork.Repository<ProcurementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            return request;
        }

        public async Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments)
        {
            var request = await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(requestId);
            if (request == null) return null;
            
            var stages = await _unitOfWork.Repository<ApprovalStage>().GetAsync(s => s.ProcurementRequestId == requestId);
            var currentStage = stages
                .Where(s => s.Decision == "PENDING")
                .OrderBy(s => s.Id)
                .FirstOrDefault();

            if (currentStage == null) 
            {
                // Fallback for seeded data: If no approval stages exist and the request is PENDING, 
                // we'll just approve it directly.
                if (request.Status?.ToUpper() == "PENDING")
                {
                    request.Status = "APPROVED";
                    request.LastModifiedAt = DateTime.UtcNow;
                    await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
                    await _unitOfWork.CompleteAsync();
                }
                return request;
            }

            currentStage.Decision = "APPROVED";
            currentStage.ApproverId = userId;
            currentStage.Comments = comments;
            currentStage.DecisionDate = DateTime.UtcNow;

            await _unitOfWork.Repository<ApprovalStage>().UpdateAsync(currentStage);

            var nextStage = stages
                .Where(s => s.Decision == "PENDING" && s.Id > currentStage.Id)
                .FirstOrDefault();

            if (nextStage == null)
            {
                request.Status = "APPROVED";
            }
            else
            {
                request.Status = $"PENDING_{nextStage.StageName.Replace(" ", "_").ToUpper()}";
            }

            request.LastModifiedAt = DateTime.UtcNow;
            
            // SQLite RowVersion handling: Ensure RowVersion is not null/empty for concurrency checks
            if (request.RowVersion == null || request.RowVersion.Length == 0)
            {
                request.RowVersion = Guid.NewGuid().ToByteArray().Take(8).ToArray();
            }

            try 
            {
                await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
                await _unitOfWork.CompleteAsync();
            }
            catch (Exception ex)
            {
                // Log or re-wrap logic errors
                throw new Exception($"Failed to commit procurement approval: {ex.Message}", ex);
            }

            return request;
        }

        private async Task ProcessStockUpdateAsync(ProcurementRequest request, string grnNumber)
        {
            var companyId = request.CompanyId;

            // 1. Handle AssetMaster
            var assetMaster = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(request.AssetMasterId ?? 0);

            if (assetMaster == null && !string.IsNullOrEmpty(request.ItemDescription))
            {
                var masters = await _unitOfWork.Repository<AssetMaster>().GetAsync(p => p.AssetName == request.ItemDescription && p.CompanyId == companyId);
                assetMaster = masters.FirstOrDefault();
            }

            if (assetMaster == null)
            {
                // Resolve or create a Category
                var categories = await _unitOfWork.Repository<AssetCategory>().GetAsync(c => c.CompanyId == companyId);
                var category = categories.FirstOrDefault();
                if (category == null)
                {
                    category = new AssetCategory { CompanyId = companyId, Name = "General", Description = "Auto-created Category" };
                    await _unitOfWork.Repository<AssetCategory>().AddAsync(category);
                    await _unitOfWork.CompleteAsync();
                }

                // Resolve or create a Supplier
                int supplierId = request.SupplierId ?? 0;
                if (supplierId == 0)
                {
                    var suppliers = await _unitOfWork.Repository<Supplier>().GetAsync(s => s.CompanyId == companyId);
                    var supplier = suppliers.FirstOrDefault();
                    if (supplier == null)
                    {
                        supplier = new Supplier { CompanyId = companyId, Name = "Default Supplier", SupplierCode = "SUP-DEF" };
                        await _unitOfWork.Repository<Supplier>().AddAsync(supplier);
                        await _unitOfWork.CompleteAsync();
                    }
                    supplierId = supplier.Id;
                }

                assetMaster = new AssetMaster
                {
                    CompanyId = companyId,
                    AssetName = request.ItemDescription,
                    AssetNumber = $"PN-{Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}",
                    WeightedAverageCost = request.EstimatedCost / (request.Quantity == 0 ? 1 : request.Quantity),
                    SellingPrice = (request.EstimatedCost / (request.Quantity == 0 ? 1 : request.Quantity)) * 1.25m,
                    CategoryId = category.Id,
                    PreferredSupplierId = supplierId
                };
                await _unitOfWork.Repository<AssetMaster>().AddAsync(assetMaster);
                await _unitOfWork.CompleteAsync(); // Commit to get the ID for related entities
            }
            else
            {
                var allStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.AssetMasterId == assetMaster.Id);
                int currentTotalQty = allStocks.Sum(s => s.AvailableQuantity + s.ReservedQuantity);
                decimal currentWacValue = assetMaster.WeightedAverageCost;
                decimal newPurchaseValue = request.EstimatedCost;

                if (currentTotalQty > 0 || request.Quantity > 0)
                {
                    assetMaster.WeightedAverageCost = ((currentTotalQty * currentWacValue) + newPurchaseValue)
                                                    / (currentTotalQty + request.Quantity);
                    await _unitOfWork.Repository<AssetMaster>().UpdateAsync(assetMaster);
                }
            }

            // 2. Handle BranchStock — ALWAYS target RK GROUPS main warehouse
            int targetBranchId = 0;

            // Find the main warehouse branch (RK GROUPS)
            var allBranches = await _unitOfWork.Repository<Branch>().GetAsync(b => b.CompanyId == companyId);
            var mainBranch = allBranches.FirstOrDefault(b =>
                b.OrganizationType != null &&
                (b.OrganizationType.Equals("MainBranch", StringComparison.OrdinalIgnoreCase) ||
                 b.OrganizationType.Equals("Main", StringComparison.OrdinalIgnoreCase) ||
                 b.OrganizationType.Equals("Warehouse", StringComparison.OrdinalIgnoreCase)));

            if (mainBranch != null)
                targetBranchId = mainBranch.Id;
            else
                targetBranchId = allBranches.FirstOrDefault()?.Id ?? 1; // fallback
            
            var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.AssetMasterId == assetMaster.Id && bs.BranchId == targetBranchId);
            var branchStock = branchStocks.FirstOrDefault();

            if (branchStock == null)
            {
                branchStock = new BranchStock
                {
                    CompanyId = companyId,
                    AssetMasterId = assetMaster.Id,
                    BranchId = targetBranchId,
                    AvailableQuantity = request.Quantity,
                    MinimumStockLevel = 5,
                    RowVersion = new byte[8]
                };
                await _unitOfWork.Repository<BranchStock>().AddAsync(branchStock);
            }
            else
            {
                branchStock.AvailableQuantity += request.Quantity;
                if (branchStock.RowVersion == null || branchStock.RowVersion.Length == 0) branchStock.RowVersion = new byte[8];
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(branchStock);
            }

            // 3. Record StockTransaction
            var transaction = new StockTransaction
            {
                CompanyId = companyId,
                BranchId = targetBranchId,
                AssetMasterId = assetMaster.Id,
                Quantity = request.Quantity,
                DeltaQuantity = request.Quantity,
                Type = TransactionType.Purchase,
                TransactionDate = DateTime.UtcNow,
                Remarks = $"Auto-update from Delivery: {grnNumber} (REQ: {request.RequestNumber ?? request.Id.ToString()})Detailed Serialized units created.",
                UnitCost = assetMaster.WeightedAverageCost,
                UnitPrice = 0,
                CreatedById = request.RequestedById
            };
            await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);

            // 4. Create Individual AssetUnits with lifecycle events
            var createdUnits = new List<AssetUnit>();
            for (int i = 1; i <= request.Quantity; i++)
            {
                var unit = new AssetUnit
                {
                    CompanyId = companyId,
                    AssetMasterId = assetMaster.Id,
                    SerialNumber = $"{assetMaster.AssetName.Replace(" ", "-")}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}-{i:D3}",
                    BranchId = targetBranchId,
                    Status = "Available",
                    PurchaseType = "FullPurchase",
                    CreatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Repository<AssetUnit>().AddAsync(unit);
                createdUnits.Add(unit);
            }

            await _unitOfWork.CompleteAsync();

            // 5. Log lifecycle events for each created unit
            foreach (var unit in createdUnits)
            {
                await _unitOfWork.Repository<AssetLifecycleEvent>().AddAsync(new AssetLifecycleEvent
                {
                    CompanyId = companyId,
                    AssetUnitId = unit.Id,
                    EventType = "Procured",
                    Description = $"Procured via {request.RequestNumber}. Stored at main warehouse.",
                    BranchId = targetBranchId,
                    PerformedById = request.RequestedById
                });
            }
        }

        public async Task<bool> RecordGRNAsync(int requestId, string grnNumber)
        {
            try 
            {
                var request = await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(requestId);
                if (request == null) return false;

                var currentStatus = request.Status?.Trim().ToUpper() ?? string.Empty;

                // If already received, don't update stock again
                if (currentStatus == "RECEIVED") return true;
                
                // Be more permissive if user is stuck in a weird state, but primarily target APPROVED
                if (currentStatus != "APPROVED" && !currentStatus.StartsWith("ORDERED")) 
                    return false;

                // Perform the stock update
                await ProcessStockUpdateAsync(request, grnNumber);

                // Update Request Status
                request.Status = "RECEIVED";
                request.LastModifiedAt = DateTime.UtcNow;
                
                await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
                
                // Final commit for all changes (BranchStock, StockTransaction, ProcurementRequest)
                var completed = await _unitOfWork.CompleteAsync();
                
                return completed > 0 || true; // Return true if we reached this point successfully
            }
            catch (Exception ex)
            {
                // In a real app we'd log this properly
                Console.WriteLine($"Error in RecordGRNAsync: {ex.Message}");
                throw; // Re-throw to show 500 or handle in controller
            }
        }

        public async Task<ProcurementRequest?> GetRequestByIdAsync(int id)
        {
            return await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(id);
        }

        public async Task<bool> DeclineRequestAsync(int requestId, string reason)
        {
            var request = await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(requestId);
            if (request == null) return false;

            var currentStatus = request.Status?.Trim().ToUpper() ?? string.Empty;
            if (currentStatus == "APPROVED" || currentStatus == "RECEIVED")
                return false;

            request.Status = "REJECTED";
            request.LastModifiedAt = DateTime.UtcNow;
            
            await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<ProcurementRequest>> GetAllRequestsAsync()
        {
            return await _unitOfWork.Repository<ProcurementRequest>()
                .GetAsync(r => true);
        }
    }
}
