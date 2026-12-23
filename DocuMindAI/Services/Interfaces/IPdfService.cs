namespace DocuMindAI.Services.Interfaces;

public interface IPdfService
{
    Task<List<PdfPageContent>> ExtractPagesAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}

public class PdfPageContent
{
    public int PageNumber { get; set; }

    public string Text { get; set; } = string.Empty;
}