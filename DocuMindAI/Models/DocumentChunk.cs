namespace DocuMindAI.Models;

public class DocumentChunk
{
    public Guid ChunkId { get; set; } = Guid.NewGuid();

    public Guid DocumentId { get; set; }

    public int ChunkIndex { get; set; }

    public int PageNumber { get; set; }

    public string Content { get; set; } = string.Empty;

    public string VectorId { get; set; } = string.Empty;

    public Document Document { get; set; } = null!;
}