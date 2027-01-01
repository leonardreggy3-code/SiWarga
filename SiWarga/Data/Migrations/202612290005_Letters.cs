using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261229000500_Letters")]
public sealed class Letters : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("jenis_surat", table => new
        {
            id_jenis_surat = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            nama_surat = table.Column<string>("varchar(100)"),
            deskripsi = table.Column<string>("varchar(max)", nullable: true)
        }, constraints: table => table.PrimaryKey("PK_jenis_surat", x => x.id_jenis_surat));
        migrationBuilder.CreateTable("permohonan_surat", table => new
        {
            id_permohonan = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            id_warga = table.Column<int>("int"), id_jenis_surat = table.Column<int>("int"),
            keperluan = table.Column<string>("varchar(max)"), nomor_surat = table.Column<string>("varchar(50)", nullable: true),
            tanggal_pengajuan = table.Column<DateTime>("datetime"), status = table.Column<string>("varchar(256)")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_permohonan_surat", x => x.id_permohonan);
            table.ForeignKey("FK_permohonan_surat_warga_id_warga", x => x.id_warga, "warga", "id_warga", onDelete: ReferentialAction.Restrict);
            table.ForeignKey("FK_permohonan_surat_jenis_surat_id_jenis_surat", x => x.id_jenis_surat, "jenis_surat", "id_jenis_surat", onDelete: ReferentialAction.Restrict);
            table.CheckConstraint("CK_permohonan_surat_status", "[status] IN ('pending', 'processing', 'approved', 'rejected')");
        });
        migrationBuilder.CreateTable("dokumen_surat", table => new
        {
            id_dokumen = table.Column<int>("int").Annotation("SqlServer:Identity", "1, 1"),
            id_permohonan = table.Column<int>("int"), nama_file = table.Column<string>("varchar(150)"),
            path_file = table.Column<string>("varchar(255)"), tanggal_upload = table.Column<DateTime>("datetime")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_dokumen_surat", x => x.id_dokumen);
            table.ForeignKey("FK_dokumen_surat_permohonan_surat_id_permohonan", x => x.id_permohonan, "permohonan_surat", "id_permohonan", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex("IX_jenis_surat_nama_surat", "jenis_surat", "nama_surat", unique: true);
        migrationBuilder.CreateIndex("IX_permohonan_surat_id_warga", "permohonan_surat", "id_warga");
        migrationBuilder.CreateIndex("IX_permohonan_surat_id_jenis_surat", "permohonan_surat", "id_jenis_surat");
        migrationBuilder.CreateIndex("IX_permohonan_surat_nomor_surat", "permohonan_surat", "nomor_surat", unique: true, filter: "[nomor_surat] IS NOT NULL");
        migrationBuilder.CreateIndex("IX_dokumen_surat_id_permohonan", "dokumen_surat", "id_permohonan");
        migrationBuilder.InsertData("jenis_surat", new[] { "id_jenis_surat", "nama_surat", "deskripsi" }, new object[,]
        {
            { 1, "Surat Keterangan Domisili", "Administrasi tempat tinggal." },
            { 2, "Surat Keterangan Usaha", "Usaha pribadi atau UMKM." },
            { 3, "Surat Pengantar Nikah", "Pendaftaran pernikahan." },
            { 4, "Surat Keterangan Tidak Mampu", "Bantuan sosial atau pendidikan." },
            { 5, "Surat Keterangan Kelahiran", "Administrasi kelahiran." },
            { 6, "Surat Keterangan Kematian", "Administrasi kematian." }
        });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("dokumen_surat");
        migrationBuilder.DropTable("permohonan_surat");
        migrationBuilder.DropTable("jenis_surat");
    }
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildLetterModel(modelBuilder);
}
