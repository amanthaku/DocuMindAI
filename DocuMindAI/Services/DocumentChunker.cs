using DocuMindAI.Services.Interfaces;

namespace DocuMindAI.Services;

public class TextChunk
{
    public int ChunkIndex { get; set; }

    public int PageNumber { get; set; }

    public string Content { get; set; } = string.Empty;
}

public class DocumentChunker
{
    public List<TextChunk> CreateChunks(
        List<PdfPageContent> pages,
        int chunkSize,
        int overlap)
    {
        if (chunkSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(chunkSize));

        if (overlap < 0 || overlap >= chunkSize)
            throw new ArgumentOutOfRangeException(nameof(overlap));

        var chunks = new List<TextChunk>();

        var index = 0;

        foreach (var page in pages)
        {
            var text = page.Text ?? string.Empty;

            for (int position = 0;
                 position < text.Length;)
            {
                var length = Math.Min(
                    chunkSize,
                    text.Length - position);

                var content = text.Substring(
                    position, length).Trim();

                if (!string.IsNullOrWhiteSpace(content))
                {
                    chunks.Add(new TextChunk
                    {
                        ChunkIndex = index++,
                        PageNumber = page.PageNumber,
                        Content = content
                    });
                }

                if (position + length >= text.Length)
                    break;

                position += chunkSize - overlap;
            }
        }

        return chunks;
    }
}