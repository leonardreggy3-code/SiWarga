using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000700_AccountExperience")]
public sealed class AccountExperience : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("user_profiles", table => new
        {
            id_user = table.Column<int>("int"), display_name = table.Column<string>("nvarchar(100)"),
            phone = table.Column<string>("varchar(15)", nullable: true), photo_path = table.Column<string>("varchar(36)", nullable: true),
            version = table.Column<byte[]>("rowversion", rowVersion: true)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_user_profiles", x => x.id_user);
            table.ForeignKey("FK_user_profiles_users_id_user", x => x.id_user, "users", "id_user", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateTable("app_notifications", table => new
        {
            id_notification = table.Column<long>("bigint").Annotation("SqlServer:Identity", "1, 1"),
            audience = table.Column<string>("varchar(12)"), module = table.Column<string>("varchar(30)"),
            id_warga = table.Column<int>("int", nullable: true), title = table.Column<string>("nvarchar(150)"),
            message = table.Column<string>("nvarchar(500)"), url = table.Column<string>("varchar(256)"), created_at = table.Column<DateTime>("datetime2")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_app_notifications", x => x.id_notification);
            table.ForeignKey("FK_app_notifications_warga_id_warga", x => x.id_warga, "warga", "id_warga", onDelete: ReferentialAction.Restrict);
            table.CheckConstraint("CK_app_notifications_audience", "[audience] IN ('resident','staff')");
            table.CheckConstraint("CK_app_notifications_recipient", "[audience] = 'resident' OR [id_warga] IS NULL");
        });
        migrationBuilder.CreateTable("notification_reads", table => new
        {
            id_user = table.Column<int>("int"), id_notification = table.Column<long>("bigint"), read_at = table.Column<DateTime>("datetime2")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_notification_reads", x => new { x.id_user, x.id_notification });
            table.ForeignKey("FK_notification_reads_users_id_user", x => x.id_user, "users", "id_user", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_notification_reads_app_notifications_id_notification", x => x.id_notification, "app_notifications", "id_notification", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_app_notifications_audience_id_warga_id_notification", "app_notifications", new[] { "audience", "id_warga", "id_notification" });
        migrationBuilder.CreateIndex("IX_app_notifications_id_warga", "app_notifications", "id_warga");
        migrationBuilder.CreateIndex("IX_notification_reads_id_notification", "notification_reads", "id_notification");
        migrationBuilder.InsertData("roles", new[] { "id_role", "nama_role" }, new object[,] { { 5, "Pengurus Inventaris" }, { 6, "Sekretaris" } });
        // Notify about real requests still awaiting action when this feature is first installed.
        migrationBuilder.Sql("""
            INSERT INTO app_notifications(audience,module,id_warga,title,message,url,created_at)
            SELECT 'staff','accounts',NULL,N'Pendaftaran warga menunggu',N'Ada akun warga yang perlu diverifikasi.','/Pengurus/VerifikasiAkun',SYSUTCDATETIME()
            FROM users WHERE status='pending' AND id_role=1;
            INSERT INTO app_notifications(audience,module,id_warga,title,message,url,created_at)
            SELECT 'staff','letters',NULL,N'Permohonan surat menunggu',N'Periksa permohonan surat yang belum selesai.',CONCAT('/Pengurus/TinjauSurat/',id_permohonan),SYSUTCDATETIME()
            FROM permohonan_surat WHERE status IN ('pending','processing');
            INSERT INTO app_notifications(audience,module,id_warga,title,message,url,created_at)
            SELECT 'staff','appointments',NULL,N'Janji temu menunggu',N'Ada permintaan janji temu yang perlu ditinjau.','/Pengurus/JanjiTemu',SYSUTCDATETIME()
            FROM janji_temu WHERE status='pending';
            INSERT INTO app_notifications(audience,module,id_warga,title,message,url,created_at)
            SELECT 'staff','inventory',NULL,N'Peminjaman perlu ditinjau',N'Ada pengajuan atau pengembalian inventaris yang perlu diperiksa.','/Pengurus/Inventaris',SYSUTCDATETIME()
            FROM peminjaman_inventaris WHERE status IN ('pending','return_pending');
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("notification_reads"); migrationBuilder.DropTable("user_profiles"); migrationBuilder.DropTable("app_notifications");
        migrationBuilder.DeleteData("roles", "id_role", 5); migrationBuilder.DeleteData("roles", "id_role", 6);
    }
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildExperienceModel(modelBuilder);
}
