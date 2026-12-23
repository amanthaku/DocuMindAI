using DocuMindAI.Services.Interfaces;

namespace DocuMindAI.Jobs;

public class DocumentProcessingJob
{
    private readonly IDocumentService _documentService;

    public DocumentProcessingJob(
        IDocumentService documentService)
    {
        _documentService = documentService;
    }

    public async Task Execute(Guid documentId)
    {
        await _documentService.ProcessDocumentAsync(documentId);
    }
}