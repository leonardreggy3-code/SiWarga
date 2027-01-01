using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> BukuKas(CancellationToken cancellationToken) =>
        View(await db.CashTransactions.AsNoTracking().OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync(cancellationToken));

    [HttpGet]
    public IActionResult TambahTransaksiKas() =>
        View(new CashTransactionForm { Date = JakartaToday() });

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> TambahTransaksiKas(CashTransactionForm form, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        if (!await db.Users.AnyAsync(x => x.Id == userId && x.Status == AccountStatus.Approved &&
                (x.Role.Name == AccountRoles.Admin || x.Role.Name == AccountRoles.Treasurer), cancellationToken)) return Forbid();
        if (form.Date is { } date && date > JakartaToday())
            ModelState.AddModelError(nameof(form.Date), "Tanggal transaksi tidak boleh mendatang.");
        if (form.Amount is { } amount && decimal.Round(amount, 2) != amount)
            ModelState.AddModelError(nameof(form.Amount), "Nominal maksimal dua angka desimal.");
        if (!form.Confirmed)
            ModelState.AddModelError(nameof(form.Confirmed), "Periksa dan konfirmasi transaksi sebelum diterbitkan kepada warga.");
        if (!ModelState.IsValid) return View(form);
        string? path = null;
        if (form.Receipt is not null)
        {
            try { path = await photoStorage.SaveAsync(form.Receipt, cancellationToken); }
            catch (InvalidDataException exception) { ModelState.AddModelError(nameof(form.Receipt), exception.Message); return View(form); }
        }
        var saved = false;
        try
        {
            db.CashTransactions.Add(new CashTransaction
            {
                UserId = userId, Kind = form.Kind, Category = form.Category.Trim(), Amount = form.Amount!.Value,
                Date = form.Date!.Value, Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
                ReceiptPath = path
            });
            await db.SaveChangesAsync(cancellationToken);
            saved = true;
        }
        finally { if (!saved && path is not null) photoStorage.Delete(path); }
        TempData["AdminMessage"] = "Transaksi kas terverifikasi tersimpan.";
        return RedirectToAction(nameof(BukuKas));
    }

    [HttpGet]
    public async Task<IActionResult> BuktiKas(int id, CancellationToken cancellationToken)
    {
        var name = await db.CashTransactions.Where(x => x.Id == id).Select(x => x.ReceiptPath).SingleOrDefaultAsync(cancellationToken);
        var path = name is null ? null : photoStorage.GetPhotoPath(name);
        if (path is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, Path.GetExtension(path) == ".png" ? "image/png" : "image/jpeg");
    }
}
