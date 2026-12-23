namespace DocuMindAI.Models;

public class ChatSession
{
    public Guid SessionId { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public string Title { get; set; } = "New Conversation";

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;

    public ICollection<ChatMessage> Messages { get; set; }
        = new List<ChatMessage>();
}