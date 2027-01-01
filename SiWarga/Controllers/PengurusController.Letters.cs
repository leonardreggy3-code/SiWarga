using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;
using SiWarga.Services;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    private Task<bool> ActiveLetterAdmin(CancellationToken ct) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
        ? db.Users.AnyAsync(x => x.Id == accountId && x.Status == AccountStatus.Approved && (x.Role.Name == AccountRoles.Admin || x.Role.Name == AccountRoles.Secretary), ct)
        : Task.FromResult(false);

    [HttpGet]
    public async Task<IActionResult> PelayananSurat(CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        return View(await db.LetterRequests.AsNoTracking().Include(x => x.Resident).Include(x => x.LetterType)
            .OrderByDescending(x => x.SubmittedAt).ThenByDescending(x => x.Id).ToListAsync(ct));
    }

    [HttpGet]
    public async Task<IActionResult> TinjauSurat(int id, CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        var request = await LetterForReview(id, ct);
        ViewData["PdfAvailable"] = await db.LetterIssues.AnyAsync(x => x.RequestId == id, ct);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost]
    public async Task<IActionResult> TinjauSurat(LetterReviewForm form, [FromServices] LetterPdfRenderer pdfRenderer, CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        var request = await LetterForReview(form.Id, ct);
        if (request is null) return NotFound();
        if (!LetterStatus.IsOpen(request.Status) || request.Status != form.OriginalStatus)
            return Conflict("Permohonan sudah diputuskan atau telah diperbarui. Muat ulang halaman.");
        if (form.Decision == LetterStatus.Processing && request.Status != LetterStatus.Pending)
            ModelState.AddModelError("", "Permohonan sudah dalam proses.");
        if (form.Decision != LetterStatus.Approved && !string.IsNullOrWhiteSpace(form.LetterNumber))
            ModelState.AddModelError("", "Nomor surat hanya boleh diisi saat menyetujui permohonan.");
        if (!ModelState.IsValid) return View(request);
        var number = string.IsNullOrWhiteSpace(form.LetterNumber) ? null : form.LetterNumber.Trim();
        var issuedAt = DateTime.UtcNow;
        if (form.Decision == LetterStatus.Approved) number ??= LetterPdfRenderer.AutomaticNumber(request.Id, issuedAt);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var changed = await db.LetterRequests.Where(x => x.Id == form.Id && x.Status == form.OriginalStatus)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, form.Decision).SetProperty(x => x.LetterNumber, number), ct);
            if (changed == 0) return Conflict("Permohonan telah diperbarui. Muat ulang halaman.");
            if (form.Decision == LetterStatus.Approved)
                db.LetterIssues.Add(new LetterIssue { RequestId = request.Id, IssuedAt = issuedAt,
                    Pdf = pdfRenderer.Render(request, number!, issuedAt) });
            var pdfMessage = form.Decision == LetterStatus.Approved ? " PDF surat siap diunduh pada detail pengajuan." : "";
            db.Notifications.Add(Notice.Resident("letters", "Pembaruan permohonan surat", $"Status surat Anda: {LetterStatus.Label(form.Decision)}.{pdfMessage}", $"/Warga/DetailSurat/{request.Id}", request.ResidentId));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 2601 or 2627)
        {
            ModelState.AddModelError("", "Nomor surat sudah digunakan.");
            return View(request);
        }
        TempData["AdminMessage"] = form.Decision == LetterStatus.Approved
            ? "Permohonan disetujui. PDF surat telah dibuat otomatis dan siap diunduh."
            : "Keputusan permohonan surat tersimpan.";
        return RedirectToAction(nameof(PelayananSurat));
    }

    private Task<LetterRequest?> LetterForReview(int id, CancellationToken ct) =>
        db.LetterRequests.AsNoTracking().Include(x => x.Resident).Include(x => x.LetterType)
            .Include(x => x.Documents).SingleOrDefaultAsync(x => x.Id == id, ct);

    [HttpGet]
    public async Task<IActionResult> SuratPdf(int id, CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        var issue = await db.LetterIssues.AsNoTracking().SingleOrDefaultAsync(x => x.RequestId == id && x.Request.Status == LetterStatus.Approved, ct);
        if (issue is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(issue.Pdf, "application/pdf", $"Surat-{id}.pdf");
    }

    // Compatibility for requests approved before automatic PDF issuance was installed.
    // Explicit POST avoids creating a document as a side effect of viewing/downloading.
    [HttpPost]
    public async Task<IActionResult> TerbitkanPdf(int id, [FromServices] LetterPdfRenderer pdfRenderer, CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var request = await db.LetterRequests.FromSqlInterpolated($"SELECT * FROM permohonan_surat WITH (UPDLOCK,HOLDLOCK) WHERE id_permohonan={id}")
            .Include(x => x.Resident).Include(x => x.LetterType).SingleOrDefaultAsync(ct);
        if (request is null) return NotFound();
        if (request.Status != LetterStatus.Approved) return Conflict("PDF hanya dapat diterbitkan untuk surat yang sudah disetujui.");
        if (!await db.LetterIssues.AnyAsync(x => x.RequestId == id, ct))
        {
            var issuedAt = DateTime.UtcNow;
            request.LetterNumber ??= LetterPdfRenderer.AutomaticNumber(id, issuedAt);
            db.LetterIssues.Add(new LetterIssue { RequestId = id, IssuedAt = issuedAt,
                Pdf = pdfRenderer.Render(request, request.LetterNumber, issuedAt) });
            db.Notifications.Add(Notice.Resident("letters", "PDF surat tersedia", "PDF surat yang sudah disetujui kini siap diunduh.", $"/Warga/DetailSurat/{id}", request.ResidentId));
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception))
            { return Conflict("Nomor surat sudah digunakan. Hubungi pengurus untuk memeriksa penomoran surat."); }
        }
        await transaction.CommitAsync(ct);
        return RedirectToAction(nameof(TinjauSurat), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> DokumenSurat(int id, [FromServices] LetterDocumentStorage storage, CancellationToken ct)
    {
        if (!await ActiveLetterAdmin(ct)) return Forbid();
        var document = await db.LetterDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        var path = document is null ? null : storage.Find(document.FilePath);
        if (document is null || path is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, "application/octet-stream", document.FileName);
    }
}
