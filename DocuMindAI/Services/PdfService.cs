using UglyToad.PdfPig;
using DocuMindAI.Services.Interfaces;

namespace DocuMindAI.Services;

public class PdfService : IPdfService
{
    public Task<List<PdfPageContent>> ExtractPagesAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var result = new List<PdfPageContent>();

        using var pdf = PdfDocument.Open(filePath);

        foreach (var page in pdf.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();

            result.Add(new PdfPageContent
            {
                PageNumber = page.Number,
                Text = page.Text
            });
        }

        return Task.FromResult(result);
    }
}