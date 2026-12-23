namespace DocuMindAI.DTOs;

public class SourceDto
{
    public Guid DocumentId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public int PageNumber { get; set; }

    public string Excerpt { get; set; } = string.Empty;

    public float Score { get; set; }
}