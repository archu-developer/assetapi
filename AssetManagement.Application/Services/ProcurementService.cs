using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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

        public async Task<ProcurementRequest> CreateRequestAsync(ProcurementRequest request)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            request.CompanyId = companyId;
            request.RequestNumber = $"REQ-{Guid.NewGuid().ToString().ToUpper().Substring(0, 6)}";
            request.Status = "PENDING_APPROVAL";
            request.CreatedAt = DateTime.UtcNow;

            // Define Approval Stages based on Dynamic Rules
            var rules = await _unitOfWork.Repository<ApprovalRule>().GetAsync(r => r.IsActive);
            var applicableRules = rules
                .Where(r => request.EstimatedCost >= r.MinAmount && request.EstimatedCost <= r.MaxAmount)
                .OrderBy(r => r.SequenceOrder)
                .ToList();

            if (!applicableRules.Any())
            {
                // Fallback to basic department approval if no rules are configured
                request.ApprovalStages = new List<ApprovalStage>
                {
                    new ApprovalStage { CompanyId = companyId, StageName = "Manager Review", Decision = "PENDING", ApproverId = 1 }
                };
            }
            else
            {
                request.ApprovalStages = applicableRules.Select(rule => new ApprovalStage
                {
                    CompanyId = companyId,
                    StageName = rule.RuleName,
                    Decision = "PENDING",
                    ApproverId = 1 
                }).ToList();
            }

            await _unitOfWork.Repository<ProcurementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            return request;
        }

        public async Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments)
        {
            var requests = await _unitOfWork.Repository<ProcurementRequest>().GetAsync(r => r.Id == requestId);
            var request = requests.FirstOrDefault();
            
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

        public async Task<bool> RecordGRNAsync(int requestId, string grnNumber, List<string> serialNumbers)
        {
            var request = await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(requestId);
            if (request == null || request.Status != "APPROVED") return false;

            var companyId = _tenantService.GetCompanyId() ?? 0;
            
            // Auto-generate assets from the GRN
            for (int i = 0; i < request.Quantity; i++)
            {
                var asset = new Asset
                {
                    CompanyId = companyId,
                    Name = request.ItemDescription,
                    AssetCode = $"AST-{Guid.NewGuid().ToString().ToUpper().Substring(0, 8)}",
                    PurchaseCost = request.EstimatedCost / request.Quantity,
                    PurchaseDate = DateTime.UtcNow,
                    GRNNumber = grnNumber,
                    SerialNumber = serialNumbers.Count > i ? serialNumbers[i] : "SN-PENDING",
                    Status = AssetStatus.Available,
                    Condition = AssetCondition.New,
                    DepartmentId = request.DepartmentId,
                    BranchId = 1, // Default nodes for initial tagging
                    RegionId = 1,
                    CategoryId = 1,
                    VendorId = 1,
                    WarrantyExpiryDate = DateTime.UtcNow.AddYears(1)
                };
                
                await _unitOfWork.Repository<Asset>().AddAsync(asset);
            }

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
