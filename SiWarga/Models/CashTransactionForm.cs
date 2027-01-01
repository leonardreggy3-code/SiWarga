using System.ComponentModel.DataAnnotations;

namespace SiWarga.Models;

public sealed class CashTransactionForm
{
    [Required, RegularExpression("^(income|expense)$", ErrorMessage = "Pilih jenis pemasukan atau pengeluaran.")]
    public string Kind { get; set; } = "";
    [Required(ErrorMessage = "Masukkan kategori transaksi."), StringLength(100)]
    public string Category { get; set; } = "";
    [Required(ErrorMessage = "Masukkan nominal."), Range(typeof(decimal), "0.01", "9999999999.99", ErrorMessage = "Nominal harus positif dan maksimal 9.999.999.999,99.")]
    public decimal? Amount { get; set; }
    [Required(ErrorMessage = "Pilih tanggal transaksi.")]
    public DateOnly? Date { get; set; }
    [StringLength(2000)]
    public string? Description { get; set; }
    public IFormFile? Receipt { get; set; }
    public bool Confirmed { get; set; }
}
