using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Services;

namespace SiWarga.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(AccountExperienceService experience) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Feed(CancellationToken ct)
    {
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        return Json(await experience.Feed(account, 20, ct));
    }
    [HttpGet]
    public async Task<IActionResult> Index(long? before, CancellationToken ct)
    {
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        ViewData["StaffLayout"] = account.Role.Name != SiWarga.Data.AccountRoles.Resident;
        return View(await experience.Feed(account, 200, ct, before));
    }
    [HttpPost]
    public async Task<IActionResult> Read(long[] ids, CancellationToken ct)
    {
        if (!ModelState.IsValid || ids.Length > 200) return BadRequest();
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        await experience.MarkRead(account, ids, ct);
        return Json(await experience.Feed(account, 20, ct));
    }
    [HttpPost]
    public async Task<IActionResult> Open(long id, CancellationToken ct)
    {
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        var item = await experience.Visible(account).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!Url.IsLocalUrl(item.Url)) return BadRequest();
        await experience.MarkRead(account, [id], ct);
        return LocalRedirect(item.Url);
    }
    [HttpPost]
    public async Task<IActionResult> ReadPage(long[] ids, CancellationToken ct)
    {
        if (ids.Length > 200) return BadRequest();
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        await experience.MarkRead(account, ids, ct);
        return RedirectToAction(nameof(Index));
    }
}
