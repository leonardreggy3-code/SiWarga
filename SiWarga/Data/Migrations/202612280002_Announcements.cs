using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261228000200_Announcements")]
public sealed class Announcements : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "pengumuman",
            columns: table => new
            {
                id_pengumuman = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                judul = table.Column<string>("varchar(150)"),
                isi = table.Column<string>("varchar(max)"),
                tanggal_pengumuman = table.Column<DateTime>("datetime")
            },
            constraints: table => table.PrimaryKey("PK_pengumuman", x => x.id_pengumuman));
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("pengumuman");

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        SiWargaDbContextModelSnapshot.BuildAnnouncementsModel(modelBuilder);
}
