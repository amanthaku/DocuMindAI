using System.Text.Json;
using DocuMindAI.Services.Interfaces;

namespace DocuMindAI.Services;

public sealed class LocalVectorService : IVectorService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _filePath;
    private List<VectorEntry> _entries = new();
    private bool _initialized;

    public LocalVectorService(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var configuredPath = configuration[
            "DocumentSettings:VectorStorePath"]
            ?? "App_Data/Vectors/vectors.json";

        _filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);
    }

    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
                return;

            var directory = Path.GetDirectoryName(_filePath)
                ?? throw new InvalidOperationException(
                    "The vector store path must include a directory.");

            Directory.CreateDirectory(directory);

            if (File.Exists(_filePath))
            {
                var json = await File.ReadAllTextAsync(
                    _filePath, cancellationToken);

                _entries = JsonSerializer.Deserialize<List<VectorEntry>>(
                    json, JsonOptions)
                    ?? throw new InvalidDataException(
                        "The local vector store contains invalid data.");
            }
            else
            {
                _entries = new List<VectorEntry>();
                await SaveAsync(_entries, cancellationToken);
            }

            _initialized = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpsertAsync(
        string vectorId,
        float[] vector,
        Guid documentId,
        string userId,
        Guid chunkId,
        int pageNumber,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(vectorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ValidateVector(vector);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureInitialized();

            var updatedEntries = _entries
                .Where(entry => !string.Equals(
                    entry.VectorId, vectorId, StringComparison.Ordinal))
                .ToList();

            updatedEntries.Add(new VectorEntry
            {
                VectorId = vectorId,
                Vector = vector.ToArray(),
                DocumentId = documentId,
                UserId = userId,
                ChunkId = chunkId,
                PageNumber = pageNumber
            });

            await SaveAsync(updatedEntries, cancellationToken);
            _entries = updatedEntries;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<VectorSearchResult>> SearchAsync(
        float[] vector,
        string userId,
        Guid? documentId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ValidateVector(vector);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureInitialized();

            var matches = new List<VectorSearchResult>();
            var queryNorm = GetNorm(vector);

            foreach (var entry in _entries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!string.Equals(entry.UserId, userId, StringComparison.Ordinal) ||
                    (documentId.HasValue && entry.DocumentId != documentId.Value))
                {
                    continue;
                }

                if (entry.Vector.Length != vector.Length)
                {
                    throw new InvalidOperationException(
                        "Stored and query vector dimensions do not match.");
                }

                matches.Add(new VectorSearchResult
                {
                    ChunkId = entry.ChunkId,
                    DocumentId = entry.DocumentId,
                    PageNumber = entry.PageNumber,
                    Score = CosineSimilarity(vector, queryNorm, entry.Vector)
                });
            }

            return matches
                .OrderByDescending(match => match.Score)
                .Take(limit)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteDocumentAsync(
        Guid documentId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureInitialized();

            var updatedEntries = _entries
                .Where(entry => entry.DocumentId != documentId ||
                    !string.Equals(entry.UserId, userId, StringComparison.Ordinal))
                .ToList();

            if (updatedEntries.Count == _entries.Count)
                return;

            await SaveAsync(updatedEntries, cancellationToken);
            _entries = updatedEntries;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task SaveAsync(
        List<VectorEntry> entries,
        CancellationToken cancellationToken)
    {
        var temporaryPath = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(entries, JsonOptions);

        await File.WriteAllTextAsync(
            temporaryPath, json, cancellationToken);

        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private void EnsureInitialized()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException(
                "The local vector store has not been initialized.");
        }
    }

    private static void ValidateVector(float[] vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (vector.Length == 0 || vector.Any(value => !float.IsFinite(value)))
        {
            throw new ArgumentException(
                "Vectors must contain finite values and cannot be empty.",
                nameof(vector));
        }
    }

    private static float GetNorm(float[] vector)
    {
        double sum = 0;
        foreach (var value in vector)
            sum += (double)value * value;

        return (float)Math.Sqrt(sum);
    }

    private static float CosineSimilarity(
        float[] query,
        float queryNorm,
        float[] stored)
    {
        var storedNorm = GetNorm(stored);
        if (queryNorm == 0 || storedNorm == 0)
            return 0;

        double dotProduct = 0;
        for (var index = 0; index < query.Length; index++)
            dotProduct += (double)query[index] * stored[index];

        return (float)(dotProduct / (queryNorm * storedNorm));
    }

    private sealed class VectorEntry
    {
        public string VectorId { get; set; } = string.Empty;

        public float[] Vector { get; set; } = Array.Empty<float>();

        public Guid DocumentId { get; set; }

        public string UserId { get; set; } = string.Empty;

        public Guid ChunkId { get; set; }

        public int PageNumber { get; set; }
    }
}
