using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000400_CashTransactions")]
public sealed class CashTransactions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("kas_transaksi", table => new
        {
            id_transaksi = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            id_user = table.Column<int>("int", nullable: true),
            jenis = table.Column<string>("varchar(20)"),
            kategori = table.Column<string>("varchar(100)"),
            nominal = table.Column<decimal>("decimal(12,2)"),
            tanggal = table.Column<DateOnly>("date"),
            keterangan = table.Column<string>("varchar(max)", nullable: true),
            bukti_transaksi = table.Column<string>("varchar(256)", nullable: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_kas_transaksi", x => x.id_transaksi);
            table.ForeignKey("FK_kas_transaksi_users_id_user", x => x.id_user, "users", "id_user", onDelete: ReferentialAction.Restrict);
            table.CheckConstraint("CK_kas_transaksi_jenis", "[jenis] IN ('income', 'expense')");
            table.CheckConstraint("CK_kas_transaksi_nominal", "[nominal] > 0");
        });
        migrationBuilder.CreateIndex("IX_kas_transaksi_id_user", "kas_transaksi", "id_user");
        migrationBuilder.CreateIndex("IX_kas_transaksi_tanggal", "kas_transaksi", "tanggal");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("kas_transaksi");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildCashModel(modelBuilder);
}
