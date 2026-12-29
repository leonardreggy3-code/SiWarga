using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000100_SocialAid")]
public sealed class SocialAidTables : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("bansos",
            table => new
            {
                id_bansos = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                nama_bansos = table.Column<string>("varchar(100)"),
                deskripsi = table.Column<string>("varchar(max)", nullable: true),
                tanggal_bansos = table.Column<DateOnly>("date", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_bansos", x => x.id_bansos));
        migrationBuilder.CreateTable("penerima_bansos",
            table => new
            {
                id_penerima = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                id_warga = table.Column<int>("int"),
                id_bansos = table.Column<int>("int"),
                status = table.Column<string>("varchar(30)")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_penerima_bansos", x => x.id_penerima);
                table.ForeignKey("FK_penerima_bansos_warga_id_warga", x => x.id_warga, "warga", "id_warga", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_penerima_bansos_bansos_id_bansos", x => x.id_bansos, "bansos", "id_bansos", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_penerima_bansos_id_warga", "penerima_bansos", "id_warga");
        migrationBuilder.CreateIndex("IX_penerima_bansos_id_bansos_id_warga", "penerima_bansos",
            new[] { "id_bansos", "id_warga" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("penerima_bansos");
        migrationBuilder.DropTable("bansos");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        SiWargaDbContextModelSnapshot.BuildSocialAidModel(modelBuilder);
}
