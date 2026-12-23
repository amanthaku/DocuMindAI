namespace DocuMindAI.DTOs;

public class ChatRequest
{
    public Guid SessionId { get; set; }

    public Guid? DocumentId { get; set; }

    public string Question { get; set; } = string.Empty;
}