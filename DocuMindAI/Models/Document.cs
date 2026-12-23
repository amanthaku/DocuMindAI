namespace DocuMindAI.Models;

public class Document
{
    public Guid DocumentId { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/pdf";

    public long FileSize { get; set; }

    public int TotalPages { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime UploadedDate { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedDate { get; set; }

    public string? ErrorMessage { get; set; }

    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();

    public DocumentSummary? Summary { get; set; }
}