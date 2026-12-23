namespace DocuMindAI.Models
{
    public class DocumentSummary
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid DocumentId { get; set; }

        public string Summary { get; set; } = string.Empty;

        public DateTime GeneratedDate { get; set; } = DateTime.UtcNow;

        public Document Document { get; set; } = null!;
    }
}
