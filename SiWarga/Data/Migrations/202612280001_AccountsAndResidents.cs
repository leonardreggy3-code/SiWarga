using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261228000100_AccountsAndResidents")]
public sealed class AccountsAndResidents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "roles",
            columns: table => new
            {
                id_role = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                nama_role = table.Column<string>("varchar(50)")
            },
            constraints: table => table.PrimaryKey("PK_roles", x => x.id_role));

        migrationBuilder.CreateTable(
            name: "warga",
            columns: table => new
            {
                id_warga = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                nik = table.Column<string>("varchar(16)"),
                nama = table.Column<string>("varchar(100)"),
                alamat = table.Column<string>("varchar(max)"),
                no_telepon = table.Column<string>("varchar(15)"),
                tanggal_lahir = table.Column<DateOnly>("date"),
                status_warga = table.Column<string>("varchar(30)")
            },
            constraints: table => table.PrimaryKey("PK_warga", x => x.id_warga));

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id_user = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
                id_role = table.Column<int>("int"),
                id_warga = table.Column<int>("int", nullable: true),
                username = table.Column<string>("varchar(50)"),
                email = table.Column<string>("varchar(100)"),
                password = table.Column<string>("varchar(100)"),
                status = table.Column<string>("varchar(20)")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.id_user);
                table.ForeignKey("FK_users_roles_id_role", x => x.id_role, "roles", "id_role", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_users_warga_id_warga", x => x.id_warga, "warga", "id_warga", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_roles_nama_role", "roles", "nama_role", unique: true);
        migrationBuilder.CreateIndex("IX_warga_nik", "warga", "nik", unique: true);
        migrationBuilder.CreateIndex("IX_users_email", "users", "email", unique: true);
        migrationBuilder.CreateIndex("IX_users_username", "users", "username", unique: true);
        migrationBuilder.CreateIndex("IX_users_id_role", "users", "id_role");
        migrationBuilder.CreateIndex("IX_users_id_warga", "users", "id_warga", unique: true,
            filter: "[id_warga] IS NOT NULL AND [status] <> 'rejected'");

        migrationBuilder.InsertData("roles", new[] { "id_role", "nama_role" },
            new object[,] { { 1, "Warga" }, { 2, "Admin RT" }, { 3, "Bendahara RT" }, { 4, "Superadmin" } });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("users");
        migrationBuilder.DropTable("roles");
        migrationBuilder.DropTable("warga");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        SiWargaDbContextModelSnapshot.BuildInitialModel(modelBuilder);
}
