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
            request.Status = "PENDING_MANAGER_APPROVAL";
            request.CreatedAt = DateTime.UtcNow;

            // Define Approval Stages for Enterprise Workflow
            var stages = new List<ApprovalStage>
            {
                new ApprovalStage 
                { 
                    CompanyId = companyId,
                    StageName = "Departmental Review",
                    Decision = "PENDING",
                    ApproverId = 1 // Placeholder: System Admin / Department Head
                },
                new ApprovalStage 
                { 
                    CompanyId = companyId,
                    StageName = "Finance Control",
                    Decision = "PENDING",
                    ApproverId = 1 // Placeholder: Finance User
                },
                new ApprovalStage 
                { 
                    CompanyId = companyId,
                    StageName = "IT Procurement",
                    Decision = "PENDING",
                    ApproverId = 1 // Placeholder: IT Manager
                }
            };

            request.ApprovalStages = stages;

            await _unitOfWork.Repository<ProcurementRequest>().AddAsync(request);
            await _unitOfWork.CompleteAsync();

            return request;
        }

        public async Task<ProcurementRequest?> ApproveStageAsync(int requestId, int userId, string comments)
        {
            var requests = await _unitOfWork.Repository<ProcurementRequest>().GetAsync(r => r.Id == requestId);
            var request = requests.FirstOrDefault();
            
            if (request == null) return null;
            
            // Fetch stages separately due to GenericRepository limitations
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

            // Determine Overall Request Status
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

        public async Task<ProcurementRequest?> GetRequestByIdAsync(int id)
        {
            return await _unitOfWork.Repository<ProcurementRequest>().GetByIdAsync(id);
        }

        public async Task<IEnumerable<ProcurementRequest>> GetPendingRequestsAsync()
        {
            return await _unitOfWork.Repository<ProcurementRequest>()
                .GetAsync(r => r.Status != "APPROVED" && r.Status != "REJECTED");
        }
    }
}
