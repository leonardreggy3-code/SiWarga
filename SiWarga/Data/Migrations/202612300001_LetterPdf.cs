using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
[Migration("20261230000100_LetterPdf")]
public sealed class LetterPdf : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateTable("letter_issues", table => new
        {
            id_permohonan = table.Column<int>("int"),
            issued_at = table.Column<DateTime>("datetime2"),
            pdf = table.Column<byte[]>("varbinary(max)")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_letter_issues", x => x.id_permohonan);
            table.ForeignKey("FK_letter_issues_permohonan_surat_id_permohonan", x => x.id_permohonan,
                "permohonan_surat", "id_permohonan", onDelete: ReferentialAction.Restrict);
        });

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("letter_issues");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => SiWargaDbContextModelSnapshot.BuildLetterPdfModel(modelBuilder);
}
