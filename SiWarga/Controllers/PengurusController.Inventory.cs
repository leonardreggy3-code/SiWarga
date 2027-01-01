using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> Inventaris(string? search, CancellationToken ct)
    {
        var query = db.InventoryItems.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search.Trim()));
        var items = await query.OrderBy(x => x.Name).Select(x => new InventoryCatalogItem(x,
            db.InventoryLoans.Where(l => l.ItemId == x.Id && (l.Status == "active" || l.Status == "return_pending")).Sum(l => (long)l.Quantity))).ToListAsync(ct);
        return View(new AdminInventoryPage(items, await db.InventoryLoans.AsNoTracking().Include(x => x.Item).Include(x => x.Resident)
            .OrderByDescending(x => x.Id).ToListAsync(ct), search));
    }

    [HttpGet]
    public async Task<IActionResult> UbahInventaris(int id, CancellationToken ct)
    {
        if (id == 0) return View(new InventoryItemForm());
        var item = await db.InventoryItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return item is null ? NotFound() : View(new InventoryItemForm { Id = id, Name = item.Name, Quantity = item.Quantity,
            Status = item.Status, Description = item.Description, OriginalQuantity = item.Quantity, OriginalStatus = item.Status });
    }

    [HttpPost]
    public async Task<IActionResult> UbahInventaris(InventoryItemForm form, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(form.Name)) ModelState.AddModelError(nameof(form.Name), "Masukkan nama barang.");
        if (!ModelState.IsValid) return View(form);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var item = form.Id == 0 ? new InventoryItem() : await InventoryStock.LockAsync(db, form.Id, ct);
        if (item is null) return NotFound();
        if (form.Id != 0 && (item.Quantity != form.OriginalQuantity || item.Status != form.OriginalStatus))
            return Conflict("Stok atau status barang sudah berubah. Muat ulang formulir.");
        var reserved = form.Id == 0 ? 0 : await InventoryStock.ReservedAsync(db, item.Id, ct);
        if (form.Quantity < reserved)
        {
            ModelState.AddModelError(nameof(form.Quantity), $"Jumlah tidak boleh kurang dari {reserved} barang yang masih dipinjam.");
            return View(form);
        }
        item.Name = form.Name.Trim(); item.Quantity = form.Quantity; item.Status = form.Status;
        item.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        if (form.Id == 0) db.InventoryItems.Add(item);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["InventoryMessage"] = "Data inventaris tersimpan.";
        return RedirectToAction(nameof(Inventaris));
    }

    [HttpGet]
    public async Task<IActionResult> HapusInventaris(int id, CancellationToken ct)
    {
        var item = await db.InventoryItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName(nameof(HapusInventaris))]
    public async Task<IActionResult> HapusInventarisConfirmed(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var item = await InventoryStock.LockAsync(db, id, ct);
        if (item is null) return NotFound();
        if (await db.InventoryLoans.AnyAsync(x => x.ItemId == id, ct))
        {
            ModelState.AddModelError("", "Barang memiliki riwayat peminjaman dan tidak dapat dihapus. Ubah status menjadi tidak dapat dipinjam.");
            return View("HapusInventaris", item);
        }
        db.InventoryItems.Remove(item);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["InventoryMessage"] = "Barang dihapus.";
        return RedirectToAction(nameof(Inventaris));
    }

    [HttpPost]
    public async Task<IActionResult> TindakPeminjaman(int id, string decision, bool confirmed, CancellationToken ct)
    {
        if (decision == "return" && !confirmed) return BadRequest("Konfirmasikan bahwa semua barang sudah diperiksa dan diterima.");
        if (decision is not ("approve" or "reject" or "return")) return BadRequest("Tindakan tidak valid.");
        var itemId = await db.InventoryLoans.Where(x => x.Id == id).Select(x => (int?)x.ItemId).SingleOrDefaultAsync(ct);
        if (itemId is null) return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var item = await InventoryStock.LockAsync(db, itemId.Value, ct);
        var loan = await db.InventoryLoans.SingleAsync(x => x.Id == id, ct);
        if (decision is "approve" or "reject")
        {
            if (loan.Status != "pending") return Conflict("Permohonan sudah ditindaklanjuti. Muat ulang halaman.");
            if (decision == "approve")
            {
                if (loan.BorrowDate < InventoryStatus.Today) return Conflict("Tanggal pinjam sudah lewat. Tolak pengajuan dan minta warga mengajukan ulang.");
                if (item is null || item.Status != "available" || loan.Quantity > item.Quantity - await InventoryStock.ReservedAsync(db, item.Id, ct))
                    return Conflict("Stok tersedia tidak mencukupi atau barang tidak dapat dipinjam.");
                loan.Status = "active";
            }
            else loan.Status = "rejected";
        }
        else
        {
            if (loan.Status is not ("active" or "return_pending")) return Conflict("Peminjaman tidak sedang aktif atau sudah dikembalikan.");
            if (loan.BorrowDate > InventoryStatus.Today) return Conflict("Tanggal pinjam belum tiba.");
            loan.Status = "returned";
            loan.ReturnDate = InventoryStatus.Today;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["InventoryMessage"] = decision == "return" ? "Pengembalian dikonfirmasi; stok tersedia kembali." : "Tindak lanjut peminjaman tersimpan.";
        return RedirectToAction(nameof(Inventaris));
    }
}
