using DocuMindAI.Data;
using DocuMindAI.Models;
using DocuMindAI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DocuMindAI.Services;

public class DocumentService : IDocumentService
{
    private readonly ApplicationDbContext _db;
    private readonly IPdfService _pdfService;
    private readonly IGeminiService _gemini;
    private readonly IVectorService _vector;
    private readonly DocumentChunker _chunker;
    private readonly IConfiguration _config;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(
        ApplicationDbContext db,
        IPdfService pdfService,
        IGeminiService gemini,
        IVectorService vector,
        DocumentChunker chunker,
        IConfiguration config,
        ILogger<DocumentService> logger)
    {
        _db = db;
        _pdfService = pdfService;
        _gemini = gemini;
        _vector = vector;
        _chunker = chunker;
        _config = config;
        _logger = logger;
    }

    public async Task ProcessDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _db.Documents
            .FirstOrDefaultAsync(
                x => x.DocumentId == documentId,
                cancellationToken);

        if (document == null)
            return;

        try
        {
            document.Status = "Processing";
            document.ErrorMessage = null;

            await _db.SaveChangesAsync(cancellationToken);

            var pages = await _pdfService.ExtractPagesAsync(
                document.FilePath, cancellationToken);

            if (pages.Count == 0 ||
                pages.All(p => string.IsNullOrWhiteSpace(p.Text)))
            {
                throw new InvalidOperationException(
                    "No selectable text was found. This PDF may require OCR.");
            }

            document.TotalPages = pages.Count;

            var chunkSize = _config.GetValue<int>(
                "DocumentSettings:ChunkSize");

            var overlap = _config.GetValue<int>(
                "DocumentSettings:ChunkOverlap");

            var chunks = _chunker.CreateChunks(
                pages, chunkSize, overlap);

            foreach (var item in chunks)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var chunkId = Guid.NewGuid();

                var embedding = await _gemini.GenerateEmbeddingAsync(
                    item.Content, cancellationToken);

                var vectorId = Guid.NewGuid().ToString();

                var entity = new DocumentChunk
                {
                    ChunkId = chunkId,
                    DocumentId = documentId,
                    ChunkIndex = item.ChunkIndex,
                    PageNumber = item.PageNumber,
                    Content = item.Content,
                    VectorId = vectorId
                };

                _db.DocumentChunks.Add(entity);

                await _db.SaveChangesAsync(cancellationToken);

                await _vector.UpsertAsync(
                    vectorId,
                    embedding,
                    documentId,
                    document.UserId,
                    chunkId,
                    item.PageNumber,
                    cancellationToken);
            }

            document.Status = "Completed";
            document.ProcessedDate = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Document {DocumentId} processed. {ChunkCount} chunks created.",
                documentId, chunks.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Document processing failed for {DocumentId}",
                documentId);

            document.Status = "Failed";
            document.ErrorMessage = ex.Message;

            await _db.SaveChangesAsync(CancellationToken.None);

            throw;
        }
    }
}