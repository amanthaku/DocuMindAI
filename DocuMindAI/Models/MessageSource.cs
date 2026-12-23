namespace DocuMindAI.Models;

public class MessageSource
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid MessageId { get; set; }

    public Guid DocumentId { get; set; }

    public Guid ChunkId { get; set; }

    public int PageNumber { get; set; }

    public ChatMessage Message { get; set; } = null!;

    public Document Document { get; set; } = null!;

    public DocumentChunk Chunk { get; set; } = null!;
}