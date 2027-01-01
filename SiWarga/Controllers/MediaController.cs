using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Resident + "," + AccountRoles.Admin + "," + AccountRoles.Secretary)]
public sealed class MediaController(SiWargaDbContext db, PhotoStorage storage) : Controller
{
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Foto(int id, CancellationToken cancellationToken)
    {
        var name = await db.GalleryPhotos.Where(x => x.Id == id).Select(x => x.PhotoPath).SingleOrDefaultAsync(cancellationToken);
        return SendPhoto(name is null ? null : storage.GetPhotoPath(name));
    }

    [HttpGet]
    public IActionResult Denah() => SendPhoto(storage.GetMapPath());

    private IActionResult SendPhoto(string? path)
    {
        if (path is null) return NotFound();
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        var first = stream.ReadByte();
        stream.Position = 0;
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, first == 137 ? "image/png" : "image/jpeg");
    }
}
