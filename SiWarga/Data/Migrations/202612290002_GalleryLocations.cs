using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000200_GalleryLocations")]
public sealed class GalleryLocations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("galeri", table => new
        {
            id_galeri = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            judul = table.Column<string>("varchar(100)"),
            deskripsi = table.Column<string>("varchar(max)", nullable: true),
            path_foto = table.Column<string>("varchar(255)"),
            tanggal_galeri = table.Column<DateTime>("datetime")
        }, constraints: table => table.PrimaryKey("PK_galeri", x => x.id_galeri));
        migrationBuilder.CreateTable("denah_lokasi", table => new
        {
            id_lokasi = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            nama_lokasi = table.Column<string>("varchar(100)"),
            kategori = table.Column<string>("varchar(50)"),
            deskripsi = table.Column<string>("varchar(max)", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_denah_lokasi", x => x.id_lokasi));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("galeri");
        migrationBuilder.DropTable("denah_lokasi");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        SiWargaDbContextModelSnapshot.BuildGalleryLocationModel(modelBuilder);
}
