using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Staff)]
[SiWarga.Security.StaffAccess]
public partial class PengurusController(SiWargaDbContext db, PhotoStorage photoStorage) : Controller
{
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
        if (role != AccountRoles.Admin) return View("StaffDashboard", role);
        var requests = await db.LetterRequests.AsNoTracking().Include(x => x.Resident).Include(x => x.LetterType)
            .OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id).Take(5).ToListAsync(ct);
        var latest = requests.Select(x => new AdminLetterRequestSummary(DateOnly.FromDateTime(x.SubmittedAt), x.Resident.Name, x.LetterType.Name, LetterStatus.Label(x.Status), x.Status)).ToList();
        ViewData["Title"] = "Dashboard Admin";
        return View(new AdminDashboardViewModel(
            await db.Users.CountAsync(x => x.Status == AccountStatus.Pending, ct),
            await db.LetterRequests.CountAsync(x => x.Status == LetterStatus.Pending || x.Status == LetterStatus.Processing, ct),
            await db.Residents.CountAsync(x => x.Status == ResidentStatus.Active, ct),
            0, latest));
    }

    public IActionResult Pengaturan() => RedirectToAction("Pengaturan", "Account");
}
