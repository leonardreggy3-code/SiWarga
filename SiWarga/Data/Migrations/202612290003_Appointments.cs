using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000300_Appointments")]
public sealed class Appointments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("janji_temu", table => new
        {
            id_janji = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            id_user = table.Column<int>("int"),
            keperluan = table.Column<string>("varchar(max)"),
            tanggal = table.Column<DateOnly>("date"),
            waktu = table.Column<TimeOnly>("time"),
            status = table.Column<string>("varchar(30)")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_janji_temu", x => x.id_janji);
            table.ForeignKey("FK_janji_temu_users_id_user", x => x.id_user, "users", "id_user", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_janji_temu_tanggal_waktu", "janji_temu", new[] { "tanggal", "waktu" }, unique: true, filter: "[status] = 'approved'");
        migrationBuilder.CreateIndex("IX_janji_temu_id_user_tanggal_waktu", "janji_temu", new[] { "id_user", "tanggal", "waktu" }, unique: true, filter: "[status] IN ('pending', 'approved')");
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("janji_temu");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildAppointmentsModel(modelBuilder);
}
