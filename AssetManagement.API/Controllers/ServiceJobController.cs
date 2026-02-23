using System;
using System.Linq;
using System.Threading.Tasks;
using AssetManagement.Application.DTOs.ServiceJob;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagement.API.Controllers
{
    // [Authorize]
    [ApiController]
    [Route("api/service-jobs")]
    public class ServiceJobController : ControllerBase
    {
        private readonly IServiceJobService _serviceJobService;

        public ServiceJobController(IServiceJobService serviceJobService)
        {
            _serviceJobService = serviceJobService;
        }

        [HttpPost("intake")]
        public async Task<IActionResult> InitiateIntake([FromBody] ServiceJobIntakeDto intakeDto)
        {
            try
            {
                var job = await _serviceJobService.InitiateIntakeAsync(intakeDto);
                return Ok(new { Message = "Service Intake Initiated Successfully", ProtocolNumber = job.ProtocolNumber, JobId = job.Id });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                // Log ex
                return StatusCode(500, new { Message = "An error occurred during intake.", Details = ex.Message });
            }
        }

        [HttpGet("pipeline")]
        public async Task<IActionResult> GetPipeline()
        {
            var jobs = await _serviceJobService.GetAllJobsAsync();
            var dtos = jobs.Select(j => new ServiceJobDto
            {
                Id = j.Id,
                ProtocolNumber = j.ProtocolNumber,
                BranchName = j.Branch?.Name ?? "Unknown",
                CustomerName = j.Customer?.Name ?? "Unknown",
                VehicleNumber = j.Vehicle?.VehicleNumber ?? j.VehicleNumberInput ?? "N/A",
                AssetName = j.Asset?.AssetCode ?? "N/A", // Or Part Name
                SerialNumber = j.Asset?.SerialNumber ?? "N/A",
                Complaint = j.Complaint,
                Status = j.Status.ToString(),
                ReportedDate = j.ReportedDate
            });
            return Ok(dtos);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetJob(int id)
        {
            var job = await _serviceJobService.GetJobByIdAsync(id);
            if (job == null) return NotFound();

            var dto = new ServiceJobDetailDto
            {
                Id = job.Id,
                ProtocolNumber = job.ProtocolNumber,
                BranchId = job.BranchId,
                BranchName = job.Branch?.Name ?? "Unknown",
                CustomerId = job.CustomerId,
                CustomerName = job.Customer?.Name ?? "Unknown",
                VehicleId = job.VehicleId,
                VehicleNumber = job.Vehicle?.VehicleNumber ?? job.VehicleNumberInput ?? "N/A",
                AssetId = job.AssetId,
                AssetCode = job.Asset?.AssetCode ?? "N/A",
                SerialNumber = job.Asset?.SerialNumber ?? "N/A",
                WarrantyProvider = job.Asset?.WarrantyProvider,
                WarrantyEndDate = job.Asset?.WarrantyEndDate,
                InsuranceProvider = job.Asset?.InsuranceProvider,
                InsuranceEndDate = job.Asset?.InsuranceEndDate,
                Complaint = job.Complaint,
                FailureCategory = job.FailureCategory.ToString(),
                PhysicalCondition = job.PhysicalCondition,
                Diagnosis = job.Diagnosis,
                WorkDone = job.WorkDone,
                ClaimType = job.ClaimType.ToString(),
                InspectionNotes = job.InspectionNotes,
                RootCause = job.RootCause,
                Decision = job.Decision,
                DecisionRemarks = job.DecisionRemarks,
                DecisionDate = job.DecisionDate,
                ReplacementAssetId = job.ReplacementAssetId,
                ReplacementSerialNumber = job.ReplacementAsset?.SerialNumber,
                Status = job.Status.ToString(),
                ReportedDate = job.ReportedDate,
                PromisedDate = job.PromisedDate,
                CompletedDate = job.CompletedDate,
                ClosedDate = job.ClosedDate,
                LaborCharges = job.LaborCharges,
                PartsTotal = job.PartsTotal,
                Logs = job.Logs?.OrderByDescending(l => l.ChangedDate).Select(l => new ServiceJobLogDto
                {
                    OldStatus = l.OldStatus.ToString(),
                    NewStatus = l.NewStatus.ToString(),
                    Remarks = l.Remarks,
                    ChangedDate = l.ChangedDate
                }).ToList() ?? new()
            };
            return Ok(dto);
        }

        [HttpPost("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] ServiceJobStatusUpdateDto updateDto)
        {
            try
            {
                await _serviceJobService.UpdateStatusAsync(id, updateDto.NewStatus, updateDto.Remarks);
                return Ok(new { Message = "Status updated successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPost("{id}/inspection")]
        public async Task<IActionResult> SubmitInspection(int id, [FromBody] ServiceJobInspectionDto inspectionDto)
        {
            try
            {
                await _serviceJobService.SubmitInspectionAsync(id, inspectionDto);
                return Ok(new { Message = "Inspection submitted successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        [HttpPost("{id}/decision")]
        public async Task<IActionResult> SubmitDecision(int id, [FromBody] ServiceJobDecisionDto decisionDto)
        {
            try
            {
                await _serviceJobService.SubmitDecisionAsync(id, decisionDto);
                return Ok(new { Message = "Decision processed successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }
    }
}
