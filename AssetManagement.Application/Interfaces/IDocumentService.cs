using AssetManagement.Application.DTOs;

namespace AssetManagement.Application.Interfaces
{
    public interface IDocumentService
    {
        Task<DocumentResponseDto> UploadDocumentAsync(DocumentUploadDto dto, int branchId, int userId);
        Task<IEnumerable<DocumentResponseDto>> GetMyDocumentsAsync(int branchId);
        Task<IEnumerable<DocumentResponseDto>> GetAllDocumentsAsync(DocumentFilterDto filter);
        Task<DocumentResponseDto?> GetDocumentByIdAsync(int id);
        Task<bool> DeleteDocumentAsync(int id);
        Task<IEnumerable<DocumentResponseDto>> GetDocumentsByEntityAsync(string entityType, int entityId);
        Task<IEnumerable<DocumentTypeDto>> GetDocumentTypesAsync();
        Task<DocumentTypeDto> CreateDocumentTypeAsync(string name);
        Task<bool> DeleteDocumentTypeAsync(int id);
    }
}
