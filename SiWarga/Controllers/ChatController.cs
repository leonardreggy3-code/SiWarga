using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;
using SiWarga.Services;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Resident + "," + AccountRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ChatController(SapaChatService chat) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Feed(int? conversationId, long? after, long? before, CancellationToken ct)
    {
        try { return Json(await chat.Feed(await chat.Actor(User, ct), conversationId, after, before, ct)); }
        catch (ChatAccessException ex) { return StatusCode(ex.Status, new { error = ex.Message }); }
    }

    [HttpGet]
    [Authorize(Roles = AccountRoles.Admin)]
    public async Task<IActionResult> Threads(string? search, CancellationToken ct)
    {
        try { return Json(await chat.Threads(await chat.Actor(User, ct), search, ct)); }
        catch (ChatAccessException ex) { return StatusCode(ex.Status, new { error = ex.Message }); }
    }

    [HttpPost, EnableRateLimiting("chat-send")]
    public async Task<IActionResult> Send(ChatSendForm form, CancellationToken ct)
    {
        try
        {
            if (!ModelState.IsValid) throw new ChatAccessException(400, "Tuliskan pesan 1–2.000 karakter.");
            var actor = await chat.Actor(User, ct);
            var id = await chat.Send(actor, form, ct);
            if (Request.Headers.Accept.ToString().Contains("application/json")) return Json(new { conversationId = id });
            return Redirect(actor.Role.Name == AccountRoles.Admin ? $"/Pengurus/SapaPakRt/{id}" : "/Warga/SapaPakRt");
        }
        catch (ChatAccessException ex) { return Failure(ex.Status, ex.Message, form); }
        catch (DbUpdateException ex) when (SiWargaDbContext.IsDuplicate(ex))
        { return Failure(409, "Permintaan kirim sedang diproses. Coba kembali dengan pesan yang sama.", form); }
    }

    private IActionResult Failure(int status, string error, ChatSendForm form)
    {
        if (Request.Headers.Accept.ToString().Contains("application/json")) return StatusCode(status, new { error });
        TempData["ChatError"] = error;
        // Keep the draft when JavaScript is disabled. Razor encodes it on the next page.
        TempData["ChatDraft"] = form.Body?.Length <= 2000 ? form.Body : null;
        return Redirect(User.IsInRole(AccountRoles.Admin) ? $"/Pengurus/SapaPakRt/{form.ConversationId}" : "/Warga/SapaPakRt");
    }

    [HttpPost]
    public async Task<IActionResult> Read(int conversationId, long lastMessageId, CancellationToken ct)
    {
        try
        {
            var actor = await chat.Actor(User, ct);
            await chat.Read(actor, conversationId, lastMessageId, ct);
            if (Request.Headers.Accept.ToString().Contains("application/json")) return NoContent();
            return Redirect(actor.Role.Name == AccountRoles.Admin ? $"/Pengurus/SapaPakRt/{conversationId}" : "/Warga/SapaPakRt");
        }
        catch (ChatAccessException ex) { return StatusCode(ex.Status, new { error = ex.Message }); }
    }
}
