using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class WargaController
{
    private Task<Resident?> ActiveLetterResident(CancellationToken ct) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
        ? db.Users.AsNoTracking().Where(x => x.Id == accountId && x.Status == AccountStatus.Approved
            && x.Role.Name == AccountRoles.Resident && x.Resident != null && x.Resident.Status == ResidentStatus.Active)
            .Select(x => x.Resident).SingleOrDefaultAsync(ct) : Task.FromResult<Resident?>(null);

    [HttpGet]
    public async Task<IActionResult> PengajuanSurat(CancellationToken ct)
    {
        if (await ActiveLetterResident(ct) is null) return Forbid();
        return View(await db.LetterTypes.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct));
    }

    [HttpGet]
    public async Task<IActionResult> FormulirSurat(int jenisSurat, CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        var type = await db.LetterTypes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == jenisSurat, ct);
        if (type is null) return RedirectToAction(nameof(PengajuanSurat));
        return View(new LetterForm { LetterTypeId = type.Id, LetterTypeName = type.Name, ResidentName = resident.Name });
    }

    [HttpPost, RequestSizeLimit(27 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 26 * 1024 * 1024)]
    public async Task<IActionResult> FormulirSurat(LetterForm form, [FromServices] LetterDocumentStorage storage, CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        var type = await db.LetterTypes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == form.LetterTypeId, ct);
        if (type is null) return BadRequest("Jenis surat tidak tersedia.");
        form.LetterTypeName = type.Name;
        form.ResidentName = resident.Name;
        if (string.IsNullOrWhiteSpace(form.Purpose))
            ModelState.AddModelError(nameof(form.Purpose), "Tuliskan keperluan surat.");
        if (form.Files.Count > LetterDocumentStorage.MaxFiles)
            ModelState.AddModelError(nameof(form.Files), "Maksimal lima dokumen pendukung.");
        if (!ModelState.IsValid) return View(form);
        var now = DateTime.UtcNow.AddHours(7);
        var request = new LetterRequest { ResidentId = resident.Id, LetterTypeId = type.Id, Purpose = form.Purpose.Trim(), SubmittedAt = now };
        var saved = false;
        try
        {
            foreach (var file in form.Files)
            {
                var (name, path) = await storage.SaveAsync(file, ct);
                request.Documents.Add(new LetterDocument { FileName = name, FilePath = path, UploadedAt = now });
            }
            db.LetterRequests.Add(request);
            await db.SaveChangesAsync(ct);
            saved = true;
        }
        catch (InvalidDataException exception)
        {
            ModelState.AddModelError(nameof(form.Files), exception.Message);
            return View(form);
        }
        finally { if (!saved) foreach (var document in request.Documents) storage.Delete(document.FilePath); }
        TempData["LetterMessage"] = "Pengajuan surat tersimpan.";
        return RedirectToAction(nameof(DetailSurat), new { id = request.Id });
    }

    [HttpGet]
    public async Task<IActionResult> RiwayatSurat(CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        return View(await db.LetterRequests.AsNoTracking().Where(x => x.ResidentId == resident.Id)
            .Include(x => x.LetterType).OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id).ToListAsync(ct));
    }

    [HttpGet]
    public async Task<IActionResult> DetailSurat(int id, CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        var request = await db.LetterRequests.AsNoTracking().Where(x => x.Id == id && x.ResidentId == resident.Id)
            .Include(x => x.LetterType).Include(x => x.Documents).SingleOrDefaultAsync(ct);
        ViewData["PdfAvailable"] = request?.Status == LetterStatus.Approved && await db.LetterIssues.AnyAsync(x => x.RequestId == id, ct);
        return request is null ? NotFound() : View(request);
    }

    [HttpGet]
    public async Task<IActionResult> SuratPdf(int id, CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        var issue = await db.LetterIssues.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == id
            && x.Request.ResidentId == resident.Id && x.Request.Status == LetterStatus.Approved, ct);
        if (issue is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(issue.Pdf, "application/pdf", $"Surat-{id}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> DokumenSurat(int id, [FromServices] LetterDocumentStorage storage, CancellationToken ct)
    {
        var resident = await ActiveLetterResident(ct);
        if (resident is null) return Forbid();
        var document = await db.LetterDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Request.ResidentId == resident.Id, ct);
        var path = document is null ? null : storage.Find(document.FilePath);
        if (document is null || path is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, "application/octet-stream", document.FileName);
    }
}
