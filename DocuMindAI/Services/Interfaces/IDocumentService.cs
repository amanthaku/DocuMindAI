using DocuMindAI.Models;

namespace DocuMindAI.Services.Interfaces;

public interface IDocumentService
{
    Task ProcessDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}