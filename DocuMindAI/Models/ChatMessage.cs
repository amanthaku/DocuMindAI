namespace DocuMindAI.Models;

public class ChatMessage
{
    public Guid MessageId { get; set; } = Guid.NewGuid();

    public Guid SessionId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ChatSession Session { get; set; } = null!;

    public ICollection<MessageSource> Sources { get; set; }
        = new List<MessageSource>();
}