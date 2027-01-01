using Microsoft.AspNetCore.Mvc;
using SiWarga.Services;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SapaPakRt(int? id, string? search, [FromServices] SapaChatService chat, CancellationToken ct)
    {
        try { return View("~/Views/Shared/SapaPakRt.cshtml", await chat.Page(await chat.Actor(User, ct), id, search, ct)); }
        catch (ChatAccessException ex) { return StatusCode(ex.Status); }
    }
}
