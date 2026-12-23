using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocuMindAI.Services.Interfaces;

namespace DocuMindAI.Services;

public class GeminiService : IGeminiService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GeminiService> _logger;

    private static readonly HttpStatusCode[] RetryableStatusCodes =
    [
        HttpStatusCode.ServiceUnavailable, // 503
        HttpStatusCode.TooManyRequests,    // 429
        HttpStatusCode.InternalServerError, // 500
        HttpStatusCode.GatewayTimeout      // 504
    ];

    public GeminiService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<GeminiService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    private string ApiKey =>
        _configuration["Gemini:ApiKey"]
        ?? throw new InvalidOperationException("Gemini API key is missing.");

    private string BaseUrl =>
        _configuration["Gemini:BaseUrl"]!;

    public async Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var model = _configuration["Gemini:EmbeddingModel"];
        var dimensions = _configuration.GetValue<int>("Gemini:EmbeddingDimensions");
        var url = $"{BaseUrl}models/{model}:embedContent";

        var body = new
        {
            content = new
            {
                parts = new[] { new { text } }
            },
            output_dimensionality = dimensions
        };

        using var response = await SendWithRetryAsync(url, body, cancellationToken);

        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);

        var values = json.RootElement
            .GetProperty("embedding")
            .GetProperty("values");

        return values.EnumerateArray()
            .Select(x => x.GetSingle())
            .ToArray();
    }

    public async Task<string> GenerateAnswerAsync(
        string prompt,
        CancellationToken cancellationToken = default)
    {
        var model = _configuration["Gemini:ChatModel"];
        var url = $"{BaseUrl}models/{model}:generateContent";

        var body = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = prompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 4096
            }
        };

        using var response = await SendWithRetryAsync(url, body, cancellationToken);

        using var json = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);

        var candidates = json.RootElement.GetProperty("candidates");
        if (candidates.GetArrayLength() == 0)
            throw new InvalidOperationException("Gemini returned no answer.");

        var parts = candidates[0]
            .GetProperty("content")
            .GetProperty("parts");

        return string.Join(
            "\n",
            parts.EnumerateArray()
                .Where(p => p.TryGetProperty("text", out _))
                .Select(p => p.GetProperty("text").GetString())
        );
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        string url,
        object body,
        CancellationToken cancellationToken,
        int maxRetries = 3)
    {
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            // Create a fresh HttpRequestMessage on every retry
            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Headers.Add("x-goog-api-key", ApiKey);
            request.Content = JsonContent.Create(body);

            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
                return response;

            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!RetryableStatusCodes.Contains(response.StatusCode) || attempt == maxRetries)
            {
                response.Dispose();
                throw new HttpRequestException(
                    $"Gemini API failed with {(int)response.StatusCode} ({response.ReasonPhrase}): {errorBody}",
                    null,
                    response.StatusCode);
            }

            response.Dispose();

            // Exponential backoff with jitter (e.g., ~1s, ~2s, ~4s)
            var delayMs = (int)(Math.Pow(2, attempt) * 1000) + Random.Shared.Next(100, 500);
            _logger.LogWarning(
                "Gemini API returned {StatusCode}. Retrying attempt {Attempt}/{MaxRetries} in {Delay}ms. Details: {Error}",
                (int)response.StatusCode, attempt + 1, maxRetries, delayMs, errorBody);

            await Task.Delay(delayMs, cancellationToken);
        }

        throw new InvalidOperationException("Retry loop exited unexpectedly.");
    }
}