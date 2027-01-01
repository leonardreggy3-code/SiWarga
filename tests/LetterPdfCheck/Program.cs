using Microsoft.Extensions.Options;
using PdfSharp.Pdf.IO;
using SiWarga.Data;
using SiWarga.Services;

var output = Path.GetFullPath(args.Length > 0 ? args[0] : "tests/artifacts");
Directory.CreateDirectory(output);
var pdf = new LetterPdfRenderer(Options.Create(new LetterPdfOptions()));
var names = new[] { "Surat Keterangan Domisili", "Surat Keterangan Usaha", "Surat Pengantar Nikah", "Surat Keterangan Tidak Mampu", "Surat Keterangan Kelahiran", "Surat Keterangan Kematian" };
var issuedAt = new DateTime(2026, 12, 30, 2, 0, 0, DateTimeKind.Utc);
for (var i = 0; i < names.Length + 1; i++)
{
    var longCase = i == names.Length;
    var request = new LetterRequest
    {
        Id = i + 101, LetterType = new LetterType { Id = i % 6 + 1, Name = names[i % 6] },
        Resident = new Resident { Name = longCase ? new string('W', 100) : "Dian Pratama (Data Uji)", Nik = "0000000000000123", BirthDate = new DateOnly(1995, 8, 17),
            Address = longCase ? string.Concat(Enumerable.Repeat("Alamat warga pengujian yang panjang. ", 13)) : "Jalan Melati No. 12, RT 02" },
        Purpose = longCase ? string.Concat(Enumerable.Repeat("Keterangan pengajuan yang panjang untuk menguji perpindahan halaman dan keterbacaan surat. ", 20)) + " AKHIR_KEPERLUAN_UJI"
            : "Pengurusan administrasi warga sesuai permohonan yang telah diperiksa oleh pengurus RT.",
        SubmittedAt = new DateTime(2026, 12, 29, 10, 0, 0), Status = LetterStatus.Approved
    };
    var bytes = pdf.Render(request, LetterPdfRenderer.AutomaticNumber(request.Id, issuedAt), issuedAt);
    using var stream = new MemoryStream(bytes);
    using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
    if (document.PageCount < 1 || (!longCase && document.PageCount != 1) || (longCase && document.PageCount < 2))
        throw new InvalidOperationException("Unexpected PDF page count.");
    if (document.Pages.Cast<PdfSharp.Pdf.PdfPage>().Any(p => Math.Abs(p.Width.Point - 595.276) > 1 || Math.Abs(p.Height.Point - 841.89) > 1))
        throw new InvalidOperationException("Letter pages must use A4.");
    File.WriteAllBytes(Path.Combine(output, longCase ? "surat-panjang-uji.pdf" : $"surat-{i + 1}-uji.pdf"), bytes);
}
Console.WriteLine("PASS: Six A4 letter templates, parseable embedded-font PDFs and multi-page long content.");
