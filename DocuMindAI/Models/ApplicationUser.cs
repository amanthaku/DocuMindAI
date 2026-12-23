using Microsoft.AspNetCore.Identity;
using System.Reflection.Metadata;

namespace DocuMindAI.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<Document> Documents { get; set; } = new List<Document>();

    public ICollection<ChatSession> ChatSessions { get; set; } = new List<ChatSession>();
}