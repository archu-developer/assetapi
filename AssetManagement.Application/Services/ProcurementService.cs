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
                PartMasterId = dto.PartMasterId,
                ItemDescription = dto.ItemDescription,
                Quantity = dto.Quantity,
                EstimatedCost = dto.EstimatedCost * dto.Quantity, // Total valuation for approval rules
                DepartmentId = dto.DepartmentId > 0 ? dto.DepartmentId : null,
                RequestedById = userId,
                RequestNumber = $"REQ-{Guid.NewGuid().ToString().ToUpper().Substring(0, 6)}",
                Status = "PENDING_APPROVAL",
                CreatedAt = DateTime.UtcNow,
                RowVersion = new byte[8] // Typical size for RowVersion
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

            if (currentStage == null) return request;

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
            await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return request;
        }

        public async Task<bool> RecordGRNAsync(int requestId, string grnNumber)
        {
            var request = await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "APPROVED") return false;

            var companyId = _tenantService.GetCompanyId() ?? 0;
            
            // 1. Handle PartMaster
            var partMasters = await _unitOfWork.Repository<PartMaster>().GetAsync(p => p.PartName == request.ItemDescription);
            var partMaster = partMasters.FirstOrDefault();

            if (partMaster == null)
            {
                partMaster = new PartMaster
                {
                    CompanyId = companyId,
                    PartName = request.ItemDescription,
                    PartNumber = $"PN-{Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}",
                    WeightedAverageCost = request.EstimatedCost / (request.Quantity == 0 ? 1 : request.Quantity),
                    SellingPrice = (request.EstimatedCost / (request.Quantity == 0 ? 1 : request.Quantity)) * 1.25m, 
                    // WarrantyMonths = 12, // Removed from entity
                    CategoryId = 1,
                    PreferredSupplierId = request.SupplierId ?? 1 // Updated Ref
                };
                await _unitOfWork.Repository<PartMaster>().AddAsync(partMaster);
                await _unitOfWork.CompleteAsync(); 
            }
            else
            {
                // Exact Weighted Average Cost Formula: New WAC = [(Total Existing Qty * Current WAC) + (New Qty * New Cost)] / (Total Existing Qty + New Qty)
                var allStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(s => s.PartMasterId == partMaster.Id);
                int currentTotalQty = allStocks.Sum(s => s.AvailableQuantity + s.ReservedQuantity); // Current sellable/held inventory
                decimal currentWacValue = partMaster.WeightedAverageCost;
                decimal newPurchaseValue = request.EstimatedCost; // request.Quantity * newCost 

                // Be careful with newPurchaseValue. EstimatedCost is usually Total or Unit? 
                // "ProcurementRequest... EstimatedCost" usually implies Total. If it's Unit, then * Qty.
                // Looking at initial code: WeightedAverageCost = request.EstimatedCost / request.Quantity. So EstimatedCost is TOTAL.
                
                if (currentTotalQty > 0 || request.Quantity > 0)
                {
                    partMaster.WeightedAverageCost = ((currentTotalQty * currentWacValue) + newPurchaseValue) 
                                                    / (currentTotalQty + request.Quantity);
                    await _unitOfWork.Repository<PartMaster>().UpdateAsync(partMaster);
                }
            }

            // 2. Handle BranchStock
            // For now, we assume the requested user's branch or a default branch.
            // Ideally ProcurementRequest should have a TargetBranchId.
            int targetBranchId = 1; // Default
            
            var branchStocks = await _unitOfWork.Repository<BranchStock>().GetAsync(bs => bs.PartMasterId == partMaster.Id && bs.BranchId == targetBranchId);
            var branchStock = branchStocks.FirstOrDefault();

            if (branchStock == null)
            {
                branchStock = new BranchStock
                {
                    CompanyId = companyId,
                    PartMasterId = partMaster.Id,
                    BranchId = targetBranchId,
                    AvailableQuantity = request.Quantity,
                    MinimumStockLevel = 5,
                    RowVersion = new byte[0] 
                };
                await _unitOfWork.Repository<BranchStock>().AddAsync(branchStock);
            }
            else
            {
                branchStock.AvailableQuantity += request.Quantity;
                await _unitOfWork.Repository<BranchStock>().UpdateAsync(branchStock);
            }

            // 3. Record StockTransaction
            var transaction = new StockTransaction
            {
                CompanyId = companyId,
                BranchId = targetBranchId,
                PartMasterId = partMaster.Id,
                Quantity = request.Quantity,
                Type = TransactionType.Purchase, // Updated Enum
                TransactionDate = DateTime.UtcNow,
                Remarks = $"GRN: {grnNumber} from Procurement Request {request.RequestNumber}",
                UnitCost = partMaster.WeightedAverageCost,
                UnitPrice = 0,
                CreatedById = 0
            };
            await _unitOfWork.Repository<StockTransaction>().AddAsync(transaction);

            request.Status = "RECEIVED";
            await _unitOfWork.Repository<ProcurementRequest>().UpdateAsync(request);
            await _unitOfWork.CompleteAsync();

            return true;
        }

        public async Task<ProcurementRequest?> GetRequestByIdAsync(int id)
        {
            return await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(id);
        }

        public async Task<IEnumerable<ProcurementRequest>> GetPendingRequestsAsync()
        {
            return await _unitOfWork.Repository<ProcurementRequest>()
                .GetAsync(r => r.Status != "RECEIVED" && r.Status != "REJECTED");
        }
    }
}
