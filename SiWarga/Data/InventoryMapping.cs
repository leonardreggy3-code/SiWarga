using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

internal static class InventoryMapping
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>(item =>
        {
            item.ToTable("inventaris", table =>
            {
                table.HasCheckConstraint("CK_inventaris_jumlah", "[jumlah] >= 0");
                table.HasCheckConstraint("CK_inventaris_status", "[status] IN ('available', 'unavailable')");
            });
            item.Property(x => x.Id).HasColumnName("id_barang");
            item.Property(x => x.Name).HasColumnName("nama_barang").HasColumnType("varchar(100)");
            item.Property(x => x.Quantity).HasColumnName("jumlah");
            item.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(50)");
            item.Property(x => x.Description).HasColumnName("keterangan").HasColumnType("varchar(max)");
        });
        modelBuilder.Entity<InventoryLoan>(loan =>
        {
            loan.ToTable("peminjaman_inventaris", table =>
            {
                table.HasCheckConstraint("CK_peminjaman_jumlah", "[jumlah_pinjam] > 0");
                table.HasCheckConstraint("CK_peminjaman_status", "[status] IN ('pending', 'active', 'return_pending', 'returned', 'rejected', 'cancelled')");
                table.HasCheckConstraint("CK_peminjaman_kembali", "([status] = 'returned' AND [tanggal_kembali] IS NOT NULL AND [tanggal_kembali] >= [tanggal_pinjam]) OR ([status] <> 'returned' AND [tanggal_kembali] IS NULL)");
            });
            loan.Property(x => x.Id).HasColumnName("id_peminjaman");
            loan.Property(x => x.ItemId).HasColumnName("id_barang");
            loan.Property(x => x.ResidentId).HasColumnName("id_warga");
            loan.Property(x => x.Quantity).HasColumnName("jumlah_pinjam");
            loan.Property(x => x.BorrowDate).HasColumnName("tanggal_pinjam").HasColumnType("date");
            loan.Property(x => x.ReturnDate).HasColumnName("tanggal_kembali").HasColumnType("date");
            loan.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(30)");
            loan.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            loan.HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
            loan.HasIndex(x => new { x.ItemId, x.Status });
        });
    }
}
