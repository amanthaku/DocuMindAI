using System.Security.Claims;
using DocuMindAI.Data;
using DocuMindAI.DTOs;
using DocuMindAI.Models;
using DocuMindAI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocuMindAI.Controllers;

[Authorize]
public class ChatController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RagService _rag;

    public ChatController(
        ApplicationDbContext db,
        RagService rag)
    {
        _db = db;
        _rag = rag;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task<IActionResult> Index(
    Guid? id,
    Guid? documentId)
    {
        var session = id.HasValue
            ? await _db.ChatSessions.FirstOrDefaultAsync(
                x => x.SessionId == id.Value &&
                     x.UserId == UserId)
            : null;

        if (session == null)
        {
            session = new ChatSession
            {
                UserId = UserId
            };

            _db.ChatSessions.Add(session);
            await _db.SaveChangesAsync();
        }

        ViewBag.SessionId = session.SessionId;
        ViewBag.SelectedDocumentId = documentId;

        ViewBag.Documents = await _db.Documents
            .Where(x => x.UserId == UserId &&
                        x.Status == "Completed")
            .Select(x => new
            {
                x.DocumentId,
                x.FileName
            })
            .ToListAsync();

        return View(session);
    }
    //public async Task<IActionResult> Index(Guid? id)
    //{
    //    var session = id.HasValue
    //        ? await _db.ChatSessions.FirstOrDefaultAsync(
    //            x => x.SessionId == id.Value &&
    //                 x.UserId == UserId)
    //        : null;

    //    if (session == null)
    //    {
    //        session = new ChatSession
    //        {
    //            UserId = UserId
    //        };

    //        _db.ChatSessions.Add(session);
    //        await _db.SaveChangesAsync();
    //    }

    //    ViewBag.SessionId = session.SessionId;

    //    ViewBag.Documents = await _db.Documents
    //        .AsNoTracking()
    //        .Where(x =>
    //            x.UserId == UserId &&
    //            x.Status == "Completed")
    //        .Select(x => new
    //        {
    //            x.DocumentId,
    //            x.FileName
    //        })
    //        .ToListAsync();

    //    return View(session);
    //}

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _rag.AskAsync(
                UserId, request, cancellationToken);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return NotFound(new
            {
                message = "Chat session or document not found."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}