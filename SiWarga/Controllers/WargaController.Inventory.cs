using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class WargaController
{
    private Task<int?> ActiveInventoryResident(CancellationToken ct) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
        ? db.Users.AsNoTracking().Where(x => x.Id == accountId && x.Status == AccountStatus.Approved && x.Role.Name == AccountRoles.Resident
            && x.Resident != null && x.Resident.Status == ResidentStatus.Active).Select(x => x.ResidentId).SingleOrDefaultAsync(ct)
        : Task.FromResult<int?>(null);

    private async Task<ResidentInventoryPage> InventoryPage(int residentId, InventoryLoanForm form, string? search, CancellationToken ct)
    {
        var query = db.InventoryItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()));
        var items = await query.OrderBy(x => x.Name).Select(x => new InventoryCatalogItem(x,
            db.InventoryLoans.Where(l => l.ItemId == x.Id && (l.Status == "active" || l.Status == "return_pending")).Sum(l => (long)l.Quantity))).ToListAsync(ct);
        return new(items, await db.InventoryLoans.AsNoTracking().Where(x => x.ResidentId == residentId).Include(x => x.Item)
            .OrderByDescending(x => x.Id).ToListAsync(ct), form, search);
    }

    [HttpGet]
    public async Task<IActionResult> Inventaris(int itemId, string? search, CancellationToken ct)
    {
        var residentId = await ActiveInventoryResident(ct);
        return residentId is null ? Forbid() : View(await InventoryPage(residentId.Value,
            new InventoryLoanForm { ItemId = itemId, BorrowDate = InventoryStatus.Today }, search, ct));
    }

    [HttpPost]
    public async Task<IActionResult> AjukanPeminjaman(InventoryLoanForm form, CancellationToken ct)
    {
        var residentId = await ActiveInventoryResident(ct);
        if (residentId is null) return Forbid();
        if (form.BorrowDate < InventoryStatus.Today) ModelState.AddModelError(nameof(form.BorrowDate), "Tanggal pinjam tidak boleh lampau (WIB).");
        if (ModelState.IsValid)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var item = await InventoryStock.LockAsync(db, form.ItemId, ct);
            if (item is null || item.Status != "available") ModelState.AddModelError("", "Barang tidak tersedia untuk dipinjam.");
            else if (form.Quantity > item.Quantity - await InventoryStock.ReservedAsync(db, form.ItemId, ct))
                ModelState.AddModelError(nameof(form.Quantity), "Stok tersedia tidak mencukupi.");
            else if (await db.InventoryLoans.AnyAsync(x => x.ResidentId == residentId.Value && x.ItemId == form.ItemId
                && x.BorrowDate == form.BorrowDate && (x.Status == "pending" || x.Status == "active" || x.Status == "return_pending"), ct))
                ModelState.AddModelError("", "Anda sudah memiliki pengajuan aktif untuk barang dan tanggal ini.");
            else
            {
                db.InventoryLoans.Add(new InventoryLoan { ItemId = form.ItemId, ResidentId = residentId.Value,
                    Quantity = form.Quantity, BorrowDate = form.BorrowDate!.Value });
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                TempData["InventoryMessage"] = "Pengajuan peminjaman tersimpan. Tunggu persetujuan pengurus.";
                return RedirectToAction(nameof(Inventaris));
            }
        }
        return View("Inventaris", await InventoryPage(residentId.Value, form, null, ct));
    }

    [HttpPost]
    public async Task<IActionResult> KonfirmasiPeminjaman(int id, string decision, bool confirmed, CancellationToken ct)
    {
        if (decision == "return" && !confirmed) return BadRequest("Konfirmasikan bahwa semua barang sudah dikembalikan.");
        var residentId = await ActiveInventoryResident(ct);
        if (residentId is null) return Forbid();
        if (decision is not ("cancel" or "return")) return BadRequest("Tindakan tidak valid.");
        var itemId = await db.InventoryLoans.Where(x => x.Id == id && x.ResidentId == residentId.Value)
            .Select(x => (int?)x.ItemId).SingleOrDefaultAsync(ct);
        if (itemId is null) return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await InventoryStock.LockAsync(db, itemId.Value, ct);
        var loan = await db.InventoryLoans.SingleAsync(x => x.Id == id && x.ResidentId == residentId.Value, ct);
        if (decision == "cancel")
        {
            if (loan.Status != "pending") return Conflict("Hanya pengajuan menunggu yang dapat dibatalkan.");
            loan.Status = "cancelled";
        }
        else
        {
            if (loan.Status != "active") return Conflict("Peminjaman tidak sedang aktif atau sudah dilaporkan kembali.");
            if (loan.BorrowDate > InventoryStatus.Today) return Conflict("Tanggal pinjam belum tiba.");
            loan.Status = "return_pending";
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["InventoryMessage"] = decision == "cancel" ? "Pengajuan dibatalkan." : "Pengembalian dilaporkan. Stok menunggu pemeriksaan pengurus.";
        return RedirectToAction(nameof(Inventaris));
    }
}
