using AssetManagement.Application.DTOs;
using AssetManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AssetManagement.API.Controllers
{
    [ApiController]
    [Route("api/documents")]
    [Authorize]
    public class DocumentController : ControllerBase
    {
        private readonly IDocumentService _documentService;

        public DocumentController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload([FromForm] DocumentUploadDto dto)
        {
            try
            {
                var branchId = int.Parse(User.FindFirstValue("BranchId") ?? "0");
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
                var result = await _documentService.UploadDocumentAsync(dto, branchId, userId);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyDocuments()
        {
            var branchId = int.Parse(User.FindFirstValue("BranchId") ?? "0");
            var docs = await _documentService.GetMyDocumentsAsync(branchId);
            return Ok(docs);
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllDocuments(
            [FromQuery] int? branchId,
            [FromQuery] string? documentType,
            [FromQuery] string? relatedEntityType,
            [FromQuery] int? relatedEntityId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] string? search)
        {
            var filter = new DocumentFilterDto
            {
                BranchId = branchId,
                DocumentType = documentType,
                RelatedEntityType = relatedEntityType,
                RelatedEntityId = relatedEntityId,
                FromDate = fromDate,
                ToDate = toDate,
                Search = search
            };
            var docs = await _documentService.GetAllDocumentsAsync(filter);
            return Ok(docs);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var doc = await _documentService.GetDocumentByIdAsync(id);
            if (doc == null) return NotFound();
            return Ok(doc);
        }

        [HttpGet("entity/{entityType}/{entityId}")]
        public async Task<IActionResult> GetByEntity(string entityType, int entityId)
        {
            var docs = await _documentService.GetDocumentsByEntityAsync(entityType, entityId);
            return Ok(docs);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _documentService.DeleteDocumentAsync(id);
            if (!result) return NotFound();
            return Ok(new { message = "Document deleted successfully" });
        }
    }
}
