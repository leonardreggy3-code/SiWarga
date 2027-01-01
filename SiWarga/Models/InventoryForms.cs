using System.ComponentModel.DataAnnotations;
using SiWarga.Data;

namespace SiWarga.Models;

public sealed class InventoryItemForm
{
    [Range(0, int.MaxValue)] public int Id { get; set; }
    [Required(ErrorMessage = "Masukkan nama barang."), StringLength(100)] public string Name { get; set; } = "";
    [Range(0, int.MaxValue, ErrorMessage = "Jumlah barang tidak boleh negatif.")] public int Quantity { get; set; }
    [Required, RegularExpression("^(available|unavailable)$")] public string Status { get; set; } = "available";
    [StringLength(4000)] public string? Description { get; set; }
    public int OriginalQuantity { get; set; }
    public string OriginalStatus { get; set; } = "available";
}

public sealed class InventoryLoanForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Pilih barang.")] public int ItemId { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Jumlah pinjam minimal satu.")] public int Quantity { get; set; } = 1;
    [Required(ErrorMessage = "Pilih tanggal pinjam.")] public DateOnly? BorrowDate { get; set; }
}

public sealed record InventoryCatalogItem(InventoryItem Item, long Reserved)
{
    public long Available => Item.Status == "available" ? Math.Max(0, Item.Quantity - Reserved) : 0;
}
public sealed record AdminInventoryPage(IReadOnlyList<InventoryCatalogItem> Items, IReadOnlyList<InventoryLoan> Loans, string? Search);
public sealed record ResidentInventoryPage(IReadOnlyList<InventoryCatalogItem> Items, IReadOnlyList<InventoryLoan> Loans, InventoryLoanForm Form, string? Search);
