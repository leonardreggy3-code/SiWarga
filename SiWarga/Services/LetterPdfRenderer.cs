using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using SiWarga.Data;

namespace SiWarga.Services;

public sealed class LetterPdfOptions
{
    public string OfficeName { get; set; } = "Pengurus RT 02";
    public string RegionName { get; set; } = "";
    public string OfficeAddress { get; set; } = "";
    public string SignerName { get; set; } = "";
}

public sealed class LetterPdfRenderer(IOptions<LetterPdfOptions> options)
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    static LetterPdfRenderer()
    {
        // The current SiWarga host is Windows; embed its installed standard fonts in the PDF.
        // A Linux deployment must configure a custom PDFsharp font resolver first.
        if (OperatingSystem.IsWindows()) GlobalFontSettings.UseWindowsFontsUnderWindows = true;
    }

    public static string AutomaticNumber(int requestId, DateTime issuedAtUtc) =>
        $"{requestId:D4}/RT02/{issuedAtUtc.AddHours(7):MM/yyyy}";

    public byte[] Render(LetterRequest request, string number, DateTime issuedAtUtc)
    {
        var settings = options.Value;
        var document = new Document();
        document.Info.Title = request.LetterType.Name;
        document.Info.Author = settings.OfficeName;
        document.Info.Subject = $"Surat nomor {number}";
        var normal = document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Times New Roman";
        normal.Font.Size = 12;
        normal.ParagraphFormat.LineSpacingRule = LineSpacingRule.OnePtFive;
        normal.ParagraphFormat.SpaceAfter = Unit.FromPoint(8);
        normal.ParagraphFormat.WidowControl = true;

        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(2.2);
        section.PageSetup.LeftMargin = Unit.FromCentimeter(2.5);
        section.PageSetup.RightMargin = Unit.FromCentimeter(2.5);
        section.PageSetup.FooterDistance = Unit.FromCentimeter(1);

        var heading = section.AddParagraph(Text(settings.OfficeName).ToUpper(Indonesian));
        heading.Format.Alignment = ParagraphAlignment.Center;
        heading.Format.Font.Size = 16;
        heading.Format.Font.Bold = true;
        heading.Format.SpaceAfter = Unit.FromPoint(0);
        heading.Format.KeepWithNext = true;
        if (!string.IsNullOrWhiteSpace(settings.RegionName)) Centered(section, settings.RegionName);
        if (!string.IsNullOrWhiteSpace(settings.OfficeAddress)) Centered(section, settings.OfficeAddress);
        var subtitle = Centered(section, "Pelayanan Administrasi Warga");
        subtitle.Format.Borders.Bottom.Width = Unit.FromPoint(1.5);
        subtitle.Format.Borders.DistanceFromBottom = Unit.FromPoint(6);
        subtitle.Format.SpaceAfter = Unit.FromPoint(20);

        var title = Centered(section, request.LetterType.Name.ToUpper(Indonesian));
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 13;
        title.Format.SpaceAfter = Unit.FromPoint(0);
        var letterNumber = Centered(section, $"Nomor: {number}");
        letterNumber.Format.SpaceAfter = Unit.FromPoint(18);

        section.AddParagraph($"{Text(settings.OfficeName)} menerangkan bahwa pemohon berikut tercatat dalam data warga RT:");
        var identity = section.AddTable();
        identity.Borders.Visible = false;
        identity.AddColumn(Unit.FromCentimeter(3.4));
        identity.AddColumn(Unit.FromCentimeter(0.4));
        identity.AddColumn(Unit.FromCentimeter(12.2));
        identity.Format.LineSpacingRule = LineSpacingRule.Single;
        identity.Format.SpaceAfter = Unit.FromPoint(6);
        IdentityRow(identity, "Nama pemohon", request.Resident.Name);
        IdentityRow(identity, "NIK", request.Resident.Nik);
        IdentityRow(identity, "Tanggal lahir", request.Resident.BirthDate.ToString("dd MMMM yyyy", Indonesian));
        IdentityRow(identity, "Alamat", request.Resident.Address);

        var purposeHeading = section.AddParagraph("Keperluan pengajuan:");
        purposeHeading.Format.Font.Bold = true;
        purposeHeading.Format.SpaceBefore = Unit.FromPoint(10);
        purposeHeading.Format.KeepWithNext = true;
        // Add plain text, never HTML or executable PDF actions from user input.
        foreach (var line in Text(request.Purpose).Split('\n')) section.AddParagraph(line);
        var closing = section.AddParagraph("Pengajuan tersebut telah diperiksa dan disetujui oleh pengurus RT. Surat ini dibuat untuk dipergunakan sesuai keperluan yang tercantum di atas.");
        closing.Format.SpaceBefore = Unit.FromPoint(8);

        var signature = section.AddTable();
        signature.Rows.LeftIndent = Unit.FromCentimeter(8.5);
        signature.AddColumn(Unit.FromCentimeter(7.5));
        signature.KeepTogether = true;
        var signCell = signature.AddRow().Cells[0];
        signCell.Format.Alignment = ParagraphAlignment.Center;
        signCell.Format.LineSpacingRule = LineSpacingRule.Single;
        signCell.AddParagraph($"Tanggal terbit: {issuedAtUtc.AddHours(7).ToString("dd MMMM yyyy", Indonesian)}");
        signCell.AddParagraph("Ketua RT 02");
        var signer = signCell.AddParagraph(string.IsNullOrWhiteSpace(settings.SignerName)
            ? "(........................................)" : Text(settings.SignerName));
        signer.Format.SpaceBefore = Unit.FromCentimeter(2);
        signer.Format.Font.Bold = true;

        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 8;
        footer.Format.Font.Color = Colors.DimGray;
        footer.Format.LineSpacingRule = LineSpacingRule.Single;
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.AddText($"Pengajuan #{request.Id} | {request.SubmittedAt.ToString("dd MMMM yyyy", Indonesian)} | Halaman ");
        footer.AddPageField(); footer.AddText(" dari "); footer.AddNumPagesField();
        footer.AddLineBreak();
        footer.AddText("Berlaku setelah ditandatangani Ketua RT. Dokumen ini belum memuat tanda tangan elektronik.");

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, closeStream: false);
        return output.ToArray();
    }

    private static Paragraph Centered(Section section, string value)
    {
        var paragraph = section.AddParagraph(Text(value));
        paragraph.Format.Alignment = ParagraphAlignment.Center;
        paragraph.Format.SpaceAfter = Unit.FromPoint(2);
        paragraph.Format.KeepWithNext = true;
        return paragraph;
    }

    private static void IdentityRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.TopPadding = Unit.FromPoint(3);
        row.BottomPadding = Unit.FromPoint(3);
        row.Cells[0].AddParagraph(label);
        row.Cells[1].AddParagraph(":");
        row.Cells[2].AddParagraph(Text(value));
    }

    private static string Text(string value)
    {
        var text = new StringBuilder();
        var run = 0;
        foreach (var rune in value.Replace("\r\n", "\n").Replace('\r', '\n').EnumerateRunes())
        {
            if (Rune.IsControl(rune) && rune.Value is not ('\n' or '\t')) continue;
            if (Rune.IsWhiteSpace(rune)) run = 0;
            else if (++run > 32) { text.Append('\u00AD'); run = 1; }
            text.Append(rune.Value == '\t' ? " " : rune.ToString());
        }
        return text.ToString();
    }
}
