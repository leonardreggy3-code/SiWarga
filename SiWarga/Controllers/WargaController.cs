using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;
using System.Globalization;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Resident)]
public class WargaController(SiWargaDbContext db) : Controller
{
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) =>
        View(await db.LatestAnnouncements().Take(4).ToListAsync(cancellationToken));

    public async Task<IActionResult> Pengumuman(CancellationToken cancellationToken) =>
        View(await db.LatestAnnouncements().ToListAsync(cancellationToken));

    public IActionResult PengajuanSurat()
    {
        return View();
    }

    public IActionResult RiwayatSurat()
    {
        var requests = GetLetterRequestSamples();

        ViewData["Title"] = "Riwayat Pengajuan Surat";
        return View(new LetterRequestHistoryViewModel(requests, requests[0].Id));
    }

    public IActionResult DetailSurat(int id)
    {
        var request = GetLetterRequestSamples().FirstOrDefault(item => item.Id == id);
        if (request is null)
        {
            return NotFound();
        }

        var documents = new List<LetterRequestRequiredDocument>
        {
            new("KTP.pdf", "450 KB", "Valid", "valid"),
            new("KartuKeluarga.pdf", "180 KB", id == 2 ? "Perlu Diunggah Ulang" : "Valid", id == 2 ? "revision" : "valid"),
            new("Surat Pengantar RT.pdf", "320 KB", "Valid", "valid")
        };

        var statusEvents = id == 2
            ? new List<LetterRequestStatusEvent>
            {
                new("05 Jul 2025, 10.15", "Pengajuan dibuat oleh Anda.", "complete"),
                new("05 Jul 2025, 14.20", "Diperiksa oleh petugas.", "complete"),
                new("05 Jul 2025, 16.30", "Perlu perbaikan. Mohon unggah ulang dokumen yang lebih jelas.", "revision")
            }
            : new List<LetterRequestStatusEvent>
            {
                new($"{request.SubmittedDate}, {request.SubmittedTime}", "Pengajuan dibuat oleh Anda.", "complete"),
                new($"{request.SubmittedDate}, 11.30", request.ReviewMessage, request.StatusKey == "revision" ? "revision" : "complete")
            };

        ViewData["Title"] = "Detail Pengajuan Surat";
        return View(new LetterRequestDetailViewModel(
            request,
            id switch
            {
                1 => "PG-J-20250714-001",
                2 => "PG-J-20250705-002",
                _ => "PG-J-20250628-003"
            },
            request.StatusKey == "revision" ? "Mohon unggah ulang dokumen yang lebih jelas." : request.ReviewMessage,
            documents,
            statusEvents));
    }

    private static List<LetterRequestHistoryItem> GetLetterRequestSamples() => new()
    {
        new(1, "14 Jul 2025", "Surat Keterangan Domisili", "Dalam Proses", "processing", "08.30", "Sedang diverifikasi oleh petugas RT.", 1, "Permohonan surat keterangan domisili sedang diperiksa oleh petugas RT."),
        new(2, "05 Jul 2025", "Surat Keterangan Usaha", "Perlu Perbaikan", "revision", "10.15", "Mohon unggah ulang dokumen yang lebih jelas.", 1, "Mohon unggah ulang dokumen yang lebih jelas."),
        new(3, "28 Jun 2025", "Surat Pengantar Nikah", "Perlu Perbaikan", "revision", "09.05", "Petugas meminta perbaikan dokumen.", 1, "Mohon lengkapi kembali dokumen pendukung sebelum surat dapat diproses.")
    };

    public IActionResult JanjiTemu()
    {
        ViewData["Title"] = "Janji Temu dengan Ketua RT";
        return View();
    }

    public async Task<IActionResult> Bansos(string? bulan, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var selectedMonth = DateTime.TryParseExact(bulan, "yyyy-MM", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsedMonth)
            ? new DateOnly(parsedMonth.Year, parsedMonth.Month, 1)
            : new DateOnly(today.Year, today.Month, 1);
        var lastDay = selectedMonth.AddDays(DateTime.DaysInMonth(selectedMonth.Year, selectedMonth.Month) - 1);
        var programs = await db.SocialAidPrograms.AsNoTracking()
            .Where(x => x.DistributionDate == null ||
                (x.DistributionDate >= selectedMonth && x.DistributionDate <= lastDay))
            .OrderBy(x => x.DistributionDate == null).ThenBy(x => x.DistributionDate).ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        var activeResidents = db.Residents.Where(x => x.Status == ResidentStatus.Active);
        var population = await activeResidents.CountAsync(cancellationToken);
        var seniors = await activeResidents.CountAsync(x => x.BirthDate <= today.AddYears(-60), cancellationToken);
        return View(new ResidentAidDashboardViewModel(
            selectedMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture), programs, population, seniors));
    }
    public async Task<IActionResult> DenahGaleri(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Denah & Galeri";
        return View(new MapGalleryViewModel(
            await db.MapLocations.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken),
            await db.GalleryPhotos.AsNoTracking().OrderByDescending(x => x.TakenOn).ThenByDescending(x => x.Id).ToListAsync(cancellationToken)));
    }

    public IActionResult RingkasanKas(string? bulan)
    {
        const string sampleMonth = "2026-11";
        var selectedMonth = DateTime.TryParseExact(
            bulan,
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedMonth)
            ? parsedMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture)
            : sampleMonth;

        var transactions = selectedMonth == sampleMonth
            ? new List<ResidentCashTransaction>
            {
                new(new DateOnly(2026, 11, 18), "Perawatan fasilitas lingkungan", "Pengeluaran", "expense", 300_000m),
                new(new DateOnly(2026, 11, 14), "Sumbangan kegiatan warga", "Pemasukan", "income", 250_000m),
                new(new DateOnly(2026, 11, 8), "Perlengkapan kerja bakti", "Pengeluaran", "expense", 380_000m),
                new(new DateOnly(2026, 11, 5), "Iuran warga November", "Pemasukan", "income", 1_200_000m)
            }
            : new List<ResidentCashTransaction>();

        var hasSampleData = transactions.Count > 0;
        ViewData["Title"] = "Ringkasan Kas RT";
        return View(new ResidentCashSummaryViewModel(
            selectedMonth,
            hasSampleData ? "Terverifikasi Pengurus RT" : "Belum ada data periode ini",
            hasSampleData ? 3_250_000m : 0m,
            hasSampleData ? 1_450_000m : 0m,
            hasSampleData ? 680_000m : 0m,
            hasSampleData ? 4_020_000m : 0m,
            transactions));
    }

    public IActionResult Inventaris()
    {
        var items = new List<ResidentInventoryItem>
        {
            new(1, "Kursi lipat", 16, "unit", 12, "Tersedia", "available"),
            new(2, "Meja lipat", 6, "unit", 4, "Tersedia", "available"),
            new(3, "Tenda warga", 2, "unit", 0, "Dipinjam", "borrowed"),
            new(4, "Pengeras suara", 1, "unit", 1, "Tersedia", "available"),
            new(5, "Peralatan kerja bakti", 10, "set", 8, "Tersedia", "available")
        };

        ViewData["Title"] = "Inventaris & Peminjaman";
        return View(new ResidentInventoryViewModel(items, items[0].Id));
    }

    public IActionResult FormulirSurat(string? jenisSurat)
    {
        var supportedTypes = new[]
        {
            "Surat Keterangan Domisili",
            "Surat Keterangan Usaha",
            "Surat Pengantar Nikah",
            "Surat Keterangan Tidak Mampu",
            "Surat Keterangan Kelahiran",
            "Surat Keterangan Kematian"
        };

        var selectedType = supportedTypes.FirstOrDefault(type =>
            string.Equals(type, jenisSurat?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (selectedType is null)
        {
            return RedirectToAction(nameof(PengajuanSurat));
        }

        var documents = selectedType == "Surat Keterangan Domisili"
            ? new List<LetterApplicationDocument>
            {
                new("ktp", "Fotokopi KTP", true),
                new("kk", "Fotokopi Kartu Keluarga (KK)", true),
                new("pengantar-rt", "Surat Pengantar RT (jika ada)", false)
            }
            : new List<LetterApplicationDocument>
            {
                new("ktp", "Fotokopi KTP", true),
                new("kk", "Fotokopi Kartu Keluarga (KK)", true),
                new("pendukung", "Dokumen pendukung sesuai keperluan (jika ada)", false)
            };

        ViewData["Title"] = "Formulir Pengajuan Surat";
        return View(new LetterApplicationViewModel(
            selectedType,
            "Afzal Mawla Ustara",
            DateOnly.FromDateTime(DateTime.Today),
            documents));
    }
}
