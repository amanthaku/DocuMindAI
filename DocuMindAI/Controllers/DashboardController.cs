using System.Security.Claims;
using DocuMindAI.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocuMindAI.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public DashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier)!;

        ViewBag.TotalDocuments = await _db.Documents.CountAsync(
            x => x.UserId == userId);

        ViewBag.CompletedDocuments = await _db.Documents.CountAsync(
            x => x.UserId == userId && x.Status == "Completed");

        ViewBag.ProcessingDocuments = await _db.Documents.CountAsync(
            x => x.UserId == userId &&
                 (x.Status == "Pending" ||
                  x.Status == "Processing"));

        ViewBag.TotalChats = await _db.ChatSessions.CountAsync(
            x => x.UserId == userId);

        ViewBag.RecentDocuments = await _db.Documents
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UploadedDate)
            .Take(5)
            .ToListAsync();

        return View();
    }
}