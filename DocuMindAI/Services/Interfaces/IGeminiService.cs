namespace DocuMindAI.Services.Interfaces;

public interface IGeminiService
{
    Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default);

    Task<string> GenerateAnswerAsync(
        string prompt,
        CancellationToken cancellationToken = default);
}