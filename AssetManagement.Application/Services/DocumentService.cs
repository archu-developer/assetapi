using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using AssetManagement.Domain.Entities;
using AssetManagement.Domain.Interfaces;
using Microsoft.AspNetCore.Hosting;

namespace AssetManagement.Application.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IUnitOfWork _uow;
        private readonly ITenantService _tenantService;
        private readonly IWebHostEnvironment _env;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".pdf", ".jpg", ".jpeg", ".png" };
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

        public DocumentService(IUnitOfWork uow, ITenantService tenantService, IWebHostEnvironment env)
        {
            _uow = uow;
            _tenantService = tenantService;
            _env = env;
        }

        public async Task<DocumentResponseDto> UploadDocumentAsync(DocumentUploadDto dto, int branchId, int userId)
        {
            var file = dto.File;

            if (file.Length > MaxFileSize)
                throw new InvalidOperationException("File size exceeds 5MB limit.");

            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
                throw new InvalidOperationException("Only PDF, JPG, and PNG files are allowed.");

            var subfolder = (dto.RelatedEntityType?.ToLower()) switch
            {
                "procurement" => "procurement",
                "asset" => "asset",
                _ => "branch"
            };

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var uploadRoot = Path.Combine(webRoot, "uploads", "documents", subfolder);
            Directory.CreateDirectory(uploadRoot);

            var uniqueName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadRoot, uniqueName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var fileExt = ext.TrimStart('.').ToLower();

            var document = new BranchDocument
            {
                FileName = file.FileName,
                FileUrl = $"/uploads/documents/{subfolder}/{uniqueName}",
                FileType = dto.DocumentType,
                FileExtension = fileExt,
                FileSize = file.Length,
                Description = dto.Description,
                BranchId = branchId,
                UploadedByUserId = userId,
                RelatedEntityType = dto.RelatedEntityType ?? "Branch",
                RelatedEntityId = dto.RelatedEntityId,
                CompanyId = _tenantService.GetCompanyId() ?? 0
            };

            await _uow.Repository<BranchDocument>().AddAsync(document);
            await _uow.CompleteAsync();

            return await MapToDto(document);
        }

        public async Task<IEnumerable<DocumentResponseDto>> GetMyDocumentsAsync(int branchId)
        {
            var docs = await _uow.Repository<BranchDocument>()
                .GetAsync(d => d.BranchId == branchId && d.RelatedEntityType == "Branch");
            var result = new List<DocumentResponseDto>();
            foreach (var d in docs.OrderByDescending(d => d.CreatedAt))
                result.Add(await MapToDto(d));
            return result;
        }

        public async Task<IEnumerable<DocumentResponseDto>> GetAllDocumentsAsync(DocumentFilterDto filter)
        {
            var docs = await _uow.Repository<BranchDocument>().GetAllAsync();
            var query = docs.AsEnumerable();

            // By default only show branch documents; procurement/asset docs are accessed via their own pages
            if (!string.IsNullOrEmpty(filter.RelatedEntityType))
                query = query.Where(d => d.RelatedEntityType == filter.RelatedEntityType);
            else
                query = query.Where(d => d.RelatedEntityType == "Branch");

            if (filter.BranchId.HasValue)
                query = query.Where(d => d.BranchId == filter.BranchId.Value);
            if (!string.IsNullOrEmpty(filter.DocumentType))
                query = query.Where(d => d.FileType == filter.DocumentType);
            if (filter.RelatedEntityId.HasValue)
                query = query.Where(d => d.RelatedEntityId == filter.RelatedEntityId.Value);
            if (filter.FromDate.HasValue)
                query = query.Where(d => d.CreatedAt >= filter.FromDate.Value);
            if (filter.ToDate.HasValue)
                query = query.Where(d => d.CreatedAt <= filter.ToDate.Value.AddDays(1));
            if (!string.IsNullOrEmpty(filter.Search))
                query = query.Where(d => d.FileName.Contains(filter.Search, StringComparison.OrdinalIgnoreCase)
                    || (d.Description?.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ?? false));

            var result = new List<DocumentResponseDto>();
            foreach (var d in query.OrderByDescending(d => d.CreatedAt))
                result.Add(await MapToDto(d));
            return result;
        }

        public async Task<DocumentResponseDto?> GetDocumentByIdAsync(int id)
        {
            var doc = await _uow.Repository<BranchDocument>().GetByIdAsync(id);
            if (doc == null) return null;
            return await MapToDto(doc);
        }

        public async Task<bool> DeleteDocumentAsync(int id)
        {
            var doc = await _uow.Repository<BranchDocument>().GetByIdAsync(id);
            if (doc == null) return false;

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var physicalPath = Path.Combine(webRoot, doc.FileUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(physicalPath))
                File.Delete(physicalPath);

            doc.IsDeleted = true;
            await _uow.Repository<BranchDocument>().UpdateAsync(doc);
            await _uow.CompleteAsync();
            return true;
        }

        public async Task<IEnumerable<DocumentResponseDto>> GetDocumentsByEntityAsync(string entityType, int entityId)
        {
            var docs = await _uow.Repository<BranchDocument>()
                .GetAsync(d => d.RelatedEntityType == entityType && d.RelatedEntityId == entityId);
            var result = new List<DocumentResponseDto>();
            foreach (var d in docs.OrderByDescending(d => d.CreatedAt))
                result.Add(await MapToDto(d));
            return result;
        }

        public async Task<IEnumerable<DocumentTypeDto>> GetDocumentTypesAsync()
        {
            var types = await _uow.Repository<DocumentType>().GetAllAsync();

            if (!types.Any())
            {
                // Seed default system types
                var companyId = _tenantService.GetCompanyId() ?? 0;
                var defaults = new[]
                {
                    "Water Bill", "Electricity Bill", "Rental Agreement",
                    "Insurance Document", "AMC Document", "Miscellaneous"
                };

                foreach (var name in defaults)
                {
                    var dt = new DocumentType
                    {
                        CompanyId = companyId,
                        Name = name,
                        IsSystem = true
                    };
                    await _uow.Repository<DocumentType>().AddAsync(dt);
                }
                await _uow.CompleteAsync();

                types = await _uow.Repository<DocumentType>().GetAllAsync();
            }

            return types.OrderBy(t => t.Name).Select(t => new DocumentTypeDto
            {
                Id = t.Id,
                Name = t.Name,
                IsSystem = t.IsSystem
            });
        }

        public async Task<DocumentTypeDto> CreateDocumentTypeAsync(string name)
        {
            var companyId = _tenantService.GetCompanyId() ?? 0;
            var docType = new DocumentType
            {
                CompanyId = companyId,
                Name = name.Trim(),
                IsSystem = false
            };

            await _uow.Repository<DocumentType>().AddAsync(docType);
            await _uow.CompleteAsync();

            return new DocumentTypeDto
            {
                Id = docType.Id,
                Name = docType.Name,
                IsSystem = docType.IsSystem
            };
        }

        public async Task<bool> DeleteDocumentTypeAsync(int id)
        {
            var docType = await _uow.Repository<DocumentType>().GetByIdAsync(id);
            if (docType == null || docType.IsSystem) return false;

            docType.IsDeleted = true;
            await _uow.Repository<DocumentType>().UpdateAsync(docType);
            await _uow.CompleteAsync();
            return true;
        }

        private async Task<DocumentResponseDto> MapToDto(BranchDocument doc)
        {
            var branch = await _uow.Repository<Branch>().GetByIdAsync(doc.BranchId ?? 0);
            var user = await _uow.Repository<User>().GetByIdAsync(doc.UploadedByUserId);

            return new DocumentResponseDto
            {
                Id = doc.Id,
                FileName = doc.FileName,
                OriginalFileName = doc.FileName,
                FileUrl = doc.FileUrl,
                FileType = doc.FileExtension.ToUpper(),
                DocumentType = doc.FileType,
                FileSize = doc.FileSize,
                Description = doc.Description,
                BranchId = doc.BranchId ?? 0,
                BranchName = branch?.Name ?? "Unknown",
                UploadedByUserId = doc.UploadedByUserId,
                UploadedByName = user?.Username ?? "Unknown",
                RelatedEntityType = doc.RelatedEntityType,
                RelatedEntityId = doc.RelatedEntityId,
                CreatedAt = doc.CreatedAt
            };
        }
    }
}
