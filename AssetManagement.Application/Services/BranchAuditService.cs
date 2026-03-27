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
    public class BranchAuditService : IBranchAuditService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantService _tenantService;

        public BranchAuditService(IUnitOfWork unitOfWork, ITenantService tenantService)
        {
            _unitOfWork = unitOfWork;
            _tenantService = tenantService;
        }

        public async Task<BranchAuditDto> CreateAuditAsync(int branchId, int userId, CreateBranchAuditDto dto)
        {
            var companyId = _tenantService.GetCompanyId() ?? throw new InvalidOperationException("Company not found");

            var now = DateTime.UtcNow;
            var month = now.Month;
            var year = now.Year;

            // Check for existing audit in same month/year for same branch
            var existing = await _unitOfWork.Repository<BranchAudit>()
                .GetAsync(a => a.BranchId == branchId && a.Month == month && a.Year == year);
            if (existing.Any())
                throw new InvalidOperationException($"An audit already exists for this branch for {month}/{year}.");

            var audit = new BranchAudit
            {
                CompanyId = companyId,
                BranchId = branchId,
                AuditedById = userId,
                Month = month,
                Year = year,
                Status = BranchAuditStatuses.Draft,
                Notes = dto.Notes
            };

            await _unitOfWork.Repository<BranchAudit>().AddAsync(audit);
            await _unitOfWork.CompleteAsync();

            // Create audit items — auto-fill SystemQuantity from BranchStock
            foreach (var itemDto in dto.Items)
            {
                var stocks = await _unitOfWork.Repository<BranchStock>()
                    .GetAsync(s => s.BranchId == branchId && s.AssetMasterId == itemDto.AssetMasterId);
                var stock = stocks.FirstOrDefault();
                var systemQty = stock?.AvailableQuantity ?? 0;

                var item = new BranchAuditItem
                {
                    CompanyId = companyId,
                    BranchAuditId = audit.Id,
                    AssetMasterId = itemDto.AssetMasterId,
                    SystemQuantity = systemQty,
                    ActualQuantity = itemDto.ActualQuantity,
                    Condition = itemDto.Condition,
                    Remarks = itemDto.Remarks
                };
                await _unitOfWork.Repository<BranchAuditItem>().AddAsync(item);
            }
            await _unitOfWork.CompleteAsync();

            return await GetAuditByIdAsync(audit.Id) ?? throw new InvalidOperationException("Failed to create audit");
        }

        public async Task<bool> SubmitAuditAsync(int auditId, int userId)
        {
            var audit = await _unitOfWork.Repository<BranchAudit>().GetByIdAsync(auditId);
            if (audit == null) return false;

            if (audit.Status != BranchAuditStatuses.Draft)
                throw new InvalidOperationException("Only draft audits can be submitted.");
            if (audit.AuditedById != userId)
                throw new InvalidOperationException("You can only submit your own audits.");

            var items = await _unitOfWork.Repository<BranchAuditItem>()
                .GetAsync(i => i.BranchAuditId == auditId);
            if (!items.Any())
                throw new InvalidOperationException("Audit must have at least one item.");

            audit.Status = BranchAuditStatuses.Submitted;
            await _unitOfWork.Repository<BranchAudit>().UpdateAsync(audit);
            await _unitOfWork.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<BranchAuditDto>> GetMyAuditsAsync(int branchId)
        {
            var audits = await _unitOfWork.Repository<BranchAudit>()
                .GetAsync(a => a.BranchId == branchId);
            var result = new List<BranchAuditDto>();
            foreach (var a in audits.OrderByDescending(a => a.CreatedAt))
                result.Add(await MapToDto(a));
            return result;
        }

        public async Task<BranchAuditDto?> GetAuditByIdAsync(int auditId)
        {
            var audit = await _unitOfWork.Repository<BranchAudit>().GetByIdAsync(auditId);
            if (audit == null) return null;
            return await MapToDto(audit);
        }

        public async Task<IEnumerable<BranchAuditDto>> GetAllAuditsAsync(string? status = null, int? branchId = null)
        {
            var audits = await _unitOfWork.Repository<BranchAudit>().GetAllAsync();
            var filtered = audits.AsEnumerable();
            if (!string.IsNullOrEmpty(status))
                filtered = filtered.Where(a => a.Status == status);
            if (branchId.HasValue)
                filtered = filtered.Where(a => a.BranchId == branchId.Value);

            var result = new List<BranchAuditDto>();
            foreach (var a in filtered.OrderByDescending(a => a.CreatedAt))
                result.Add(await MapToDto(a));
            return result;
        }

        public async Task<BranchAuditDto?> ReviewAuditAsync(int auditId, int adminUserId, ReviewBranchAuditDto dto)
        {
            var audit = await _unitOfWork.Repository<BranchAudit>().GetByIdAsync(auditId);
            if (audit == null) return null;

            if (audit.Status != BranchAuditStatuses.Submitted)
                throw new InvalidOperationException("Only submitted audits can be reviewed.");

            if (dto.Decision != BranchAuditStatuses.Approved && dto.Decision != BranchAuditStatuses.Rejected)
                throw new InvalidOperationException("Decision must be APPROVED or REJECTED.");

            audit.Status = dto.Decision;
            audit.ReviewedById = adminUserId;
            audit.ReviewedAt = DateTime.UtcNow;
            audit.ReviewRemarks = dto.ReviewRemarks;

            await _unitOfWork.Repository<BranchAudit>().UpdateAsync(audit);
            await _unitOfWork.CompleteAsync();

            return await GetAuditByIdAsync(auditId);
        }

        // ── Helper ──

        private async Task<BranchAuditDto> MapToDto(BranchAudit audit)
        {
            var branch = await _unitOfWork.Repository<Branch>().GetByIdAsync(audit.BranchId);
            var auditedBy = await _unitOfWork.Repository<User>().GetByIdAsync(audit.AuditedById);

            string? reviewedByName = null;
            if (audit.ReviewedById.HasValue)
            {
                var reviewer = (await _unitOfWork.Repository<User>().GetAsync(u => u.Id == audit.ReviewedById.Value, true)).FirstOrDefault();
                reviewedByName = reviewer?.Username;
            }

            var items = await _unitOfWork.Repository<BranchAuditItem>()
                .GetAsync(i => i.BranchAuditId == audit.Id);

            var itemDtos = new List<BranchAuditItemDto>();
            foreach (var item in items)
            {
                var asset = await _unitOfWork.Repository<AssetMaster>().GetByIdAsync(item.AssetMasterId);
                itemDtos.Add(new BranchAuditItemDto
                {
                    Id = item.Id,
                    AssetMasterId = item.AssetMasterId,
                    AssetName = asset?.AssetName ?? "",
                    AssetNumber = asset?.AssetNumber ?? "",
                    SystemQuantity = item.SystemQuantity,
                    ActualQuantity = item.ActualQuantity,
                    Condition = item.Condition,
                    Remarks = item.Remarks,
                    Difference = item.ActualQuantity - item.SystemQuantity
                });
            }

            return new BranchAuditDto
            {
                Id = audit.Id,
                BranchId = audit.BranchId,
                BranchName = branch?.Name ?? "",
                AuditedByName = auditedBy?.Username ?? "",
                Month = audit.Month,
                Year = audit.Year,
                Status = audit.Status,
                Notes = audit.Notes,
                ReviewedByName = reviewedByName,
                ReviewedAt = audit.ReviewedAt,
                ReviewRemarks = audit.ReviewRemarks,
                CreatedAt = audit.CreatedAt,
                Items = itemDtos,
                TotalSystemQty = itemDtos.Sum(i => i.SystemQuantity),
                TotalActualQty = itemDtos.Sum(i => i.ActualQuantity),
                DiscrepancyCount = itemDtos.Count(i => i.Difference != 0)
            };
        }
    }
}
