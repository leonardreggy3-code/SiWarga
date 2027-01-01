using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000600_Inventory")]
public sealed class Inventory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("inventaris", table => new
        {
            id_barang = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            nama_barang = table.Column<string>("varchar(100)"), jumlah = table.Column<int>("int"),
            status = table.Column<string>("varchar(50)"), keterangan = table.Column<string>("varchar(max)", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_inventaris", x => x.id_barang);
            table.CheckConstraint("CK_inventaris_jumlah", "[jumlah] >= 0");
            table.CheckConstraint("CK_inventaris_status", "[status] IN ('available', 'unavailable')");
        });
        migrationBuilder.CreateTable("peminjaman_inventaris", table => new
        {
            id_peminjaman = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            id_barang = table.Column<int>("int"), id_warga = table.Column<int>("int"), jumlah_pinjam = table.Column<int>("int"),
            tanggal_pinjam = table.Column<DateOnly>("date"), tanggal_kembali = table.Column<DateOnly>("date", nullable: true),
            status = table.Column<string>("varchar(30)")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_peminjaman_inventaris", x => x.id_peminjaman);
            table.ForeignKey("FK_peminjaman_inventaris_inventaris_id_barang", x => x.id_barang, "inventaris", "id_barang", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_peminjaman_inventaris_warga_id_warga", x => x.id_warga, "warga", "id_warga", onDelete: ReferentialAction.Restrict);
            table.CheckConstraint("CK_peminjaman_jumlah", "[jumlah_pinjam] > 0");
            table.CheckConstraint("CK_peminjaman_status", "[status] IN ('pending', 'active', 'return_pending', 'returned', 'rejected', 'cancelled')");
            table.CheckConstraint("CK_peminjaman_kembali", "([status] = 'returned' AND [tanggal_kembali] IS NOT NULL AND [tanggal_kembali] >= [tanggal_pinjam]) OR ([status] <> 'returned' AND [tanggal_kembali] IS NULL)");
        });
        migrationBuilder.CreateIndex("IX_peminjaman_inventaris_id_barang_status", "peminjaman_inventaris", new[] { "id_barang", "status" });
        migrationBuilder.CreateIndex("IX_peminjaman_inventaris_id_warga", "peminjaman_inventaris", "id_warga");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("peminjaman_inventaris");
        migrationBuilder.DropTable("inventaris");
    }
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildInventoryModel(modelBuilder);
}
