using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

public sealed class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public string Status { get; set; } = "available";
    public string? Description { get; set; }
}

public sealed class InventoryLoan
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public InventoryItem Item { get; set; } = null!;
    public int ResidentId { get; set; }
    public Resident Resident { get; set; } = null!;
    public int Quantity { get; set; }
    public DateOnly BorrowDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public string Status { get; set; } = "pending";
}

public static class InventoryStatus
{
    public static string ItemLabel(string status) => status == "available" ? "Dapat dipinjam" : "Tidak dapat dipinjam";
    public static string LoanLabel(string status) => status switch
    {
        "pending" => "Menunggu", "active" => "Dipinjam", "return_pending" => "Menunggu pemeriksaan pengembalian",
        "returned" => "Dikembalikan", "rejected" => "Ditolak", "cancelled" => "Dibatalkan", _ => status
    };
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
}

public static class InventoryStock
{
    // All stock-changing paths lock the item first, then read/update loans in the same transaction.
    // Pending requests do not reserve stock; approved loans reserve it until an admin confirms return.
    public static Task<InventoryItem?> LockAsync(SiWargaDbContext db, int id, CancellationToken ct) =>
        db.InventoryItems.FromSqlInterpolated($"SELECT * FROM [inventaris] WITH (UPDLOCK, HOLDLOCK) WHERE [id_barang] = {id}")
            .SingleOrDefaultAsync(ct);

    public static Task<long> ReservedAsync(SiWargaDbContext db, int id, CancellationToken ct) =>
        db.InventoryLoans.Where(x => x.ItemId == id && (x.Status == "active" || x.Status == "return_pending"))
            .SumAsync(x => (long)x.Quantity, ct);
}
