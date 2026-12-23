namespace DocuMindAI.DTOs;

public class ChatResponse
{
    public string Answer { get; set; } = string.Empty;

    public List<SourceDto> Sources { get; set; } = new();
}