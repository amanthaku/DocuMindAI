using System.Security.Claims;
using DocuMindAI.Data;
using DocuMindAI.Jobs;
using DocuMindAI.Models;
using DocuMindAI.Services.Interfaces;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocuMindAI.Controllers;

[Authorize]
public class DocumentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly IBackgroundJobClient _jobs;
    private readonly IVectorService _vector;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        ApplicationDbContext db,
        IConfiguration config,
        IBackgroundJobClient jobs,
        IVectorService vector,
        ILogger<DocumentsController> logger)
    {
        _db = db;
        _config = config;
        _jobs = jobs;
        _vector = vector;
        _logger = logger;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var documents = await _db.Documents
            .AsNoTracking()
            .Where(x => x.UserId == UserId)
            .OrderByDescending(x => x.UploadedDate)
            .ToListAsync();

        return View(documents);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(21 * 1024 * 1024)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Select a PDF file." });

        if (!string.Equals(
            Path.GetExtension(file.FileName),
            ".pdf",
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Only PDF files are allowed." });
        }

        var maxSize = _config.GetValue<long>(
            "DocumentSettings:MaxFileSizeMB") * 1024 * 1024;

        if (file.Length > maxSize)
            return BadRequest(new { message = "PDF size exceeds the allowed limit." });

        // Basic PDF signature check. Do not rely on extension or MIME alone.
        var header = new byte[5];

        await using (var input = file.OpenReadStream())
        {
            var count = await input.ReadAsync(
                header.AsMemory(0, 5), cancellationToken);

            if (count != 5 ||
                System.Text.Encoding.ASCII.GetString(header) != "%PDF-")
            {
                return BadRequest(new { message = "Invalid PDF file." });
            }
        }

        var root = Path.GetFullPath(
            _config["DocumentSettings:StoragePath"]!);

        Directory.CreateDirectory(root);

        var documentId = Guid.NewGuid();
        var storedFileName = $"{documentId:N}.pdf";

        var filePath = Path.Combine(root, storedFileName);

        await using (var stream = new FileStream(
            filePath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var document = new Document
        {
            DocumentId = documentId,
            UserId = UserId,
            FileName = Path.GetFileName(file.FileName),
            StoredFileName = storedFileName,
            FilePath = filePath,
            ContentType = "application/pdf",
            FileSize = file.Length,
            Status = "Pending"
        };

        try
        {
            _db.Documents.Add(document);
            await _db.SaveChangesAsync(cancellationToken);

            _jobs.Enqueue<DocumentProcessingJob>(
                job => job.Execute(documentId));

            return Ok(new
            {
                success = true,
                documentId,
                message = "PDF uploaded. Processing has started."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to register uploaded PDF.");

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);

            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Status(Guid id)
    {
        var document = await _db.Documents
            .AsNoTracking()
            .Where(x =>
                x.DocumentId == id &&
                x.UserId == UserId)
            .Select(x => new
            {
                x.DocumentId,
                x.FileName,
                x.Status,
                x.TotalPages,
                x.ErrorMessage
            })
            .FirstOrDefaultAsync();

        if (document == null)
            return NotFound();

        return Json(document);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var document = await _db.Documents
            .FirstOrDefaultAsync(x =>
                x.DocumentId == id &&
                x.UserId == UserId);

        if (document == null)
            return NotFound();

        await _vector.DeleteDocumentAsync(
            document.DocumentId, UserId);

        var filePath = document.FilePath;

        _db.Documents.Remove(document);

        await _db.SaveChangesAsync();

        if (System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);

        return Ok(new { success = true });
    }
}