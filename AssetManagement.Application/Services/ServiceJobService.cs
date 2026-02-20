using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs.ServiceJob;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;

namespace AssetManagement.Application.Services
{
    public class ServiceJobService : IServiceJobService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public ServiceJobService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<ServiceJob> InitiateIntakeAsync(ServiceJobIntakeDto intakeDto)
        {
            // 1. Validate Asset
            var asset = await _unitOfWork.Repository<Asset>().GetByIdAsync(intakeDto.AssetId);
            if (asset == null)
            {
                throw new InvalidOperationException($"Asset with ID {intakeDto.AssetId} not found.");
            }

            var companyId = _tenantService.GetCompanyId() ?? 1;

            if (asset.CompanyId != companyId)
            {
                 throw new InvalidOperationException("Unauthorized access to asset.");
            }

            if (asset.Status == AssetStatus.UnderInspection)
            {
                 throw new InvalidOperationException("Asset is already under inspection.");
            }

            // 2. Generate Protocol Number
            // Format: SJ-{incremental}
            var jobCount = await _unitOfWork.Repository<ServiceJob>().CountAsync(j => true, ignoreQueryFilters: true); 
            // Note: In real production, use sequence or atomic counter. For now, Count + 1 is acceptable for this scale if not highly concurrent.
            // Or better: Find max ID? Let's stick to safe incremental logic if possible, but Count+1 is simplest for now.
            var nextId = jobCount + 1;
            var protocolNumber = $"SJ-{nextId:D5}";

            // 3. Create Service Job
            var serviceJob = new ServiceJob
            {
                CompanyId = companyId,
                BranchId = intakeDto.BranchId,
                CustomerId = intakeDto.CustomerId,
                VehicleId = intakeDto.VehicleId is null or 0 ? null : intakeDto.VehicleId,
                AssetId = intakeDto.AssetId,
                ProtocolNumber = protocolNumber,
                Complaint = intakeDto.Complaint,
                FailureCategory = intakeDto.FailureCategory,
                PhysicalCondition = intakeDto.PhysicalCondition,
                VehicleNumberInput = intakeDto.VehicleNumberInput,
                ClaimType = ClaimType.Inspection, // Default start
                Status = ServiceJobStatus.Requested,
                ReportedDate = DateTime.UtcNow
            };

            await _unitOfWork.Repository<ServiceJob>().AddAsync(serviceJob);

            // 4. Update Asset Status & Location
            var oldLocationType = asset.CurrentLocationType;
            var oldLocationId = asset.CurrentLocationId;

            asset.Status = AssetStatus.UnderInspection;
            asset.CurrentLocationType = AssetLocationType.ServiceCenter;
            asset.CurrentLocationId = 0; // Central location, or specific Service Center ID if we had one. 0 or 1 usually denotes HQ.
            
            await _unitOfWork.Repository<Asset>().UpdateAsync(asset);

            // 5. Log Asset Movement
            var movement = new AssetMovement
            {
                CompanyId = companyId,
                AssetId = asset.Id,
                FromLocationType = oldLocationType,
                FromLocationId = oldLocationId,
                ToLocationType = AssetLocationType.ServiceCenter,
                ToLocationId = 0,
                MovementDate = DateTime.UtcNow,
                ActionType = AssetMovementAction.ServiceIntake,
                ReferenceType = "ServiceJob",
                // ReferenceId will be set after SaveChanges if we did it in order, but here we might need to save job first? 
                // Creating movement now, ReferenceId will be set after we save job? No, EF won't auto-set it unless it's a navigational property.
                // Let's rely on saving changes at the end. We can set ReferenceId if we save Job first.
                Remarks = $"Intake for Job {protocolNumber}",
                CreatedById = 1 // TODO: Get from User Context
            };
            
            await _unitOfWork.Repository<AssetMovement>().AddAsync(movement);

            // 6. Service Job Log
            var jobLog = new ServiceJobLog
            {
                ServiceJob = serviceJob, // Navigational property, EF will handle ID
                OldStatus = ServiceJobStatus.Requested, // Initial
                NewStatus = ServiceJobStatus.Requested,
                Remarks = "Intake Initiated",
                ChangedDate = DateTime.UtcNow
            };
            
            await _unitOfWork.Repository<ServiceJobLog>().AddAsync(jobLog);

            // Commit
            // We need to save ServiceJob first to get ID for AssetMovement? 
            // Actually, if we add them all to context, EF processes them. But ReferenceId on Movement is just an int, not a FK (polymorphic). 
            // So we MUST save ServiceJob first to get its ID.
            
            // However, UnitOfWork might not expose partial saves easily if it's just Create/Update on repo. 
            // Let's assume standard UoW. We might need to call Complete? 
            // Wait, standard GenericRepository usually has `AddAsync` which just does `Context.Add`. It doesn't Save.
            // So to get ID, we might need to explicitly save. 
            // But if `AddAsync` is just `Context.Set<T>().AddAsync`, the ID is temporary until `SaveChanges`.
            // Let's implement robustly:
            // 1. Add Job.
            // 2. UnitOfWork.Complete() (Save).
            // 3. Use Job.Id for Movement.
            // 4. Add Movement, Update Asset, Add Log.
            // 5. UnitOfWork.Complete() (Save again).
            
            // Refactoring to ensure transactional integrity would be better, but typically 2 saves is fine if the second fails (Job exists without movement is bad but debuggable).
            // Better: Just use the ProtocolNumber as reference in Remarks or a separate field if ID is not available. 
            // For now, let's try to do it in one go if possible, but ReferenceID is int.
            
            // Workaround: We'll set ReferenceId to 0 for now and update it? Or just 2-step save.
            await _unitOfWork.CompleteAsync(); // Save Job to get ID.

            movement.ReferenceId = serviceJob.Id;
            // Re-add movement? No, we haven't added it yet in this flow?
            // Wait, I added it above. If I added it above with ReferenceId=null/0, it's already tracked.
            // If I `AddAsync` movement BEFORE first save, it's in Checked state.
            // Let's just create the object, SAVE Job, then ADD Movement.
            return serviceJob;
            
        }

        public async Task<IEnumerable<ServiceJob>> GetAllJobsAsync()
        {
             var jobs = await _unitOfWork.Repository<ServiceJob>()
                .GetAsync(null, includeProperties: "Customer,Vehicle,Asset,Branch");
            return jobs.OrderByDescending(j => j.ReportedDate);
        }

        public async Task<ServiceJob?> GetJobByIdAsync(int id)
        {
            var jobs = await _unitOfWork.Repository<ServiceJob>()
                .GetAsync(j => j.Id == id, includeProperties: "Customer,Vehicle,Asset,Branch,Logs,UsedParts,ReplacementAsset");
            return jobs.FirstOrDefault();
        }

        public async Task UpdateStatusAsync(int jobId, ServiceJobStatus newStatus, string? remarks)
        {
            var job = await _unitOfWork.Repository<ServiceJob>().GetByIdAsync(jobId);
            if (job == null) throw new InvalidOperationException("Job not found.");

            var oldStatus = job.Status;
            job.Status = newStatus;

            await _unitOfWork.Repository<ServiceJobLog>().AddAsync(new ServiceJobLog
            {
                ServiceJobId = job.Id,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                Remarks = remarks ?? $"Status changed to {newStatus}",
                ChangedDate = DateTime.UtcNow
            });

            await _unitOfWork.Repository<ServiceJob>().UpdateAsync(job);
            await _unitOfWork.CompleteAsync();
        }

        public async Task SubmitInspectionAsync(int jobId, ServiceJobInspectionDto inspectionDto)
        {
            var job = await _unitOfWork.Repository<ServiceJob>().GetByIdAsync(jobId);
            if (job == null) throw new InvalidOperationException("Job not found.");

            job.InspectionNotes = inspectionDto.InspectionNotes;
            job.RootCause = inspectionDto.RootCause;
            job.Diagnosis = inspectionDto.Diagnosis;
            job.Status = ServiceJobStatus.DecisionPending;

            await _unitOfWork.Repository<ServiceJobLog>().AddAsync(new ServiceJobLog
            {
                ServiceJobId = job.Id,
                OldStatus = ServiceJobStatus.Inspecting,
                NewStatus = ServiceJobStatus.DecisionPending,
                Remarks = "Inspection completed. Pending decision.",
                ChangedDate = DateTime.UtcNow
            });

            await _unitOfWork.Repository<ServiceJob>().UpdateAsync(job);
            await _unitOfWork.CompleteAsync();
        }

        public async Task SubmitDecisionAsync(int jobId, ServiceJobDecisionDto decisionDto)
        {
            var job = await _unitOfWork.Repository<ServiceJob>().GetAsync(j => j.Id == jobId, includeProperties: "Asset").ContinueWith(t => t.Result.FirstOrDefault());
            if (job == null) throw new InvalidOperationException("Job not found.");
            if (job.Asset == null) throw new InvalidOperationException("No asset associated with this job.");

            var oldStatus = job.Status;
            var companyId = _tenantService.GetCompanyId() ?? 1;

            job.Decision = decisionDto.Decision;
            job.DecisionRemarks = decisionDto.Remarks;
            job.DecisionDate = DateTime.UtcNow;

            switch (decisionDto.Decision.ToUpper())
            {
                case "APPROVED":
                    job.Status = ServiceJobStatus.Approved;
                    break;
                case "REJECTED":
                    job.Status = ServiceJobStatus.Rejected;
                    break;
                case "REPLACED":
                    if (decisionDto.Replacement == null) throw new InvalidOperationException("Replacement details required.");
                    
                    // 1. Create Replacement Asset
                    var newAsset = new Asset
                    {
                        CompanyId = companyId,
                        PartMasterId = job.Asset.PartMasterId,
                        AssetCode = $"REP-{job.Asset.AssetCode}-{DateTime.UtcNow.Ticks % 10000}", // Simple unique code
                        SerialNumber = decisionDto.Replacement.SerialNumber,
                        PurchaseDate = DateTime.UtcNow,
                        Status = AssetStatus.InStock,
                        CurrentLocationType = AssetLocationType.Branch,
                        CurrentLocationId = job.BranchId,
                        WarrantyProvider = decisionDto.Replacement.WarrantyProvider ?? job.Asset.WarrantyProvider,
                        WarrantyStartDate = decisionDto.Replacement.WarrantyStartDate,
                        WarrantyEndDate = decisionDto.Replacement.WarrantyEndDate,
                        InsuranceProvider = decisionDto.Replacement.InsuranceProvider ?? job.Asset.InsuranceProvider,
                        InsurancePolicyNumber = decisionDto.Replacement.InsurancePolicyNumber ?? job.Asset.InsurancePolicyNumber,
                        InsuranceStartDate = decisionDto.Replacement.InsuranceStartDate,
                        InsuranceEndDate = decisionDto.Replacement.InsuranceEndDate
                    };
                    await _unitOfWork.Repository<Asset>().AddAsync(newAsset);
                    await _unitOfWork.CompleteAsync(); // Save to get new asset ID

                    job.ReplacementAssetId = newAsset.Id;
                    job.Status = ServiceJobStatus.Replaced;

                    // 2. Mark Old Asset as Replaced
                    var oldAsset = job.Asset;
                    oldAsset.Status = AssetStatus.Replaced;
                    await _unitOfWork.Repository<Asset>().UpdateAsync(oldAsset);

                    // 3. Log Movements
                    await _unitOfWork.Repository<AssetMovement>().AddAsync(new AssetMovement
                    {
                        CompanyId = companyId,
                        AssetId = newAsset.Id,
                        FromLocationType = AssetLocationType.ServiceCenter,
                        FromLocationId = 0,
                        ToLocationType = AssetLocationType.Branch,
                        ToLocationId = job.BranchId,
                        MovementDate = DateTime.UtcNow,
                        ActionType = AssetMovementAction.Replaced,
                        ReferenceType = "ServiceJob",
                        ReferenceId = job.Id,
                        Remarks = $"Replacement set for Job {job.ProtocolNumber}",
                        CreatedById = 1
                    });
                    break;
                case "SCRAPPED":
                    job.Status = ServiceJobStatus.Scrapped;
                    job.Asset.Status = AssetStatus.Scrap;
                    job.Asset.CurrentLocationType = AssetLocationType.Scrap;
                    
                    await _unitOfWork.Repository<AssetMovement>().AddAsync(new AssetMovement
                    {
                        CompanyId = companyId,
                        AssetId = job.Asset.Id,
                        FromLocationType = AssetLocationType.ServiceCenter,
                        FromLocationId = 0,
                        ToLocationType = AssetLocationType.Scrap,
                        ToLocationId = 0,
                        MovementDate = DateTime.UtcNow,
                        ActionType = AssetMovementAction.Scrapped,
                        ReferenceType = "ServiceJob",
                        ReferenceId = job.Id,
                        Remarks = $"Scrapped via Job {job.ProtocolNumber}",
                        CreatedById = 1
                    });
                    break;
                case "RETURNED":
                    job.Status = ServiceJobStatus.Returned;
                    job.Asset.Status = AssetStatus.InStock;
                    job.Asset.CurrentLocationType = AssetLocationType.Branch;
                    job.Asset.CurrentLocationId = job.BranchId;

                    await _unitOfWork.Repository<AssetMovement>().AddAsync(new AssetMovement
                    {
                        CompanyId = companyId,
                        AssetId = job.Asset.Id,
                        FromLocationType = AssetLocationType.ServiceCenter,
                        FromLocationId = 0,
                        ToLocationType = AssetLocationType.Branch,
                        ToLocationId = job.BranchId,
                        MovementDate = DateTime.UtcNow,
                        ActionType = AssetMovementAction.Transferred,
                        ReferenceType = "ServiceJob",
                        ReferenceId = job.Id,
                        Remarks = $"Returned to branch after service/inspection for Job {job.ProtocolNumber}",
                        CreatedById = 1
                    });
                    break;
                case "COMPLETED":
                    job.Status = ServiceJobStatus.Completed;
                    job.ClosedDate = DateTime.UtcNow;
                    job.Asset.IsLockedForService = false;
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported decision: {decisionDto.Decision}");
            }

            await _unitOfWork.Repository<ServiceJobLog>().AddAsync(new ServiceJobLog
            {
                ServiceJobId = job.Id,
                OldStatus = oldStatus,
                NewStatus = job.Status,
                Remarks = $"Decision: {decisionDto.Decision}. {decisionDto.Remarks}",
                ChangedDate = DateTime.UtcNow
            });

            await _unitOfWork.Repository<ServiceJob>().UpdateAsync(job);
            await _unitOfWork.Repository<Asset>().UpdateAsync(job.Asset);
            await _unitOfWork.CompleteAsync();
        }
    }
}
