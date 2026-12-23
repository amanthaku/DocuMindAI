namespace DocuMindAI.Services.Interfaces;

public interface IVectorService
{
    Task InitializeAsync(CancellationToken cancellationToken = default);

    Task UpsertAsync(
        string vectorId,
        float[] vector,
        Guid documentId,
        string userId,
        Guid chunkId,
        int pageNumber,
        CancellationToken cancellationToken = default);

    Task<List<VectorSearchResult>> SearchAsync(
        float[] vector,
        string userId,
        Guid? documentId,
        int limit,
        CancellationToken cancellationToken = default);

    Task DeleteDocumentAsync(
        Guid documentId,
        string userId,
        CancellationToken cancellationToken = default);
}

public class VectorSearchResult
{
    public Guid ChunkId { get; set; }

    public Guid DocumentId { get; set; }

    public int PageNumber { get; set; }

    public float Score { get; set; }
}