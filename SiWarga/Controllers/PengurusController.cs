using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Admin)]
public partial class PengurusController(SiWargaDbContext db, PhotoStorage photoStorage) : Controller
{
    public IActionResult Dashboard()
    {
        var latestRequests = new List<AdminLetterRequestSummary>
        {
            new(new DateOnly(2025, 7, 15), "Andi Pratama", "Surat Keterangan Domisili", "Dalam Proses", "processing"),
            new(new DateOnly(2025, 7, 14), "Siti Rahmawati", "Surat Keterangan Usaha", "Disetujui", "approved"),
            new(new DateOnly(2025, 7, 12), "Budi Santoso", "Surat Pengantar Nikah", "Ditolak", "rejected")
        };

        ViewData["Title"] = "Dashboard Admin";
        return View(new AdminDashboardViewModel(3, 5, 124, 42, latestRequests));
    }

    public IActionResult Inventaris()
    {
        var items = new List<AdminInventoryItem>
        {
            new(1, "Kursi lipat", 16, "unit", 12),
            new(2, "Meja lipat", 6, "unit", 4),
            new(3, "Tenda warga", 2, "unit", 0),
            new(4, "Pengeras suara", 1, "unit", 1),
            new(5, "Peralatan kerja bakti", 10, "set", 8)
        };

        var loans = new List<AdminInventoryLoan>
        {
            new(1, "Siti Rahmawati", 1, "Kursi lipat", 4, new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 21), "Persiapan pertemuan warga", "Menunggu", "pending"),
            new(2, "Budi Santoso", 3, "Tenda warga", 1, new DateOnly(2026, 11, 18), new DateOnly(2026, 11, 20), "Kegiatan warga", "Dipinjam", "active"),
            new(3, "Ani Wijaya", 4, "Pengeras suara", 1, new DateOnly(2026, 11, 10), new DateOnly(2026, 11, 10), "Acara lingkungan", "Dikembalikan", "returned")
        };

        ViewData["Title"] = "Inventaris & Peminjaman";
        return View(new AdminInventoryViewModel(items, loans));
    }

    public IActionResult BukuKas()
    {
        var transactions = new List<AdminCashTransaction>
        {
            new(new DateOnly(2025, 7, 15), "Pemasukan", "Iuran warga Juli 2025", 500_000m, "income"),
            new(new DateOnly(2025, 7, 12), "Pengeluaran", "Pembelian alat kebersihan", 200_000m, "expense"),
            new(new DateOnly(2025, 7, 10), "Pemasukan", "Donasi kegiatan RT", 300_000m, "income"),
            new(new DateOnly(2025, 7, 8), "Pengeluaran", "Konsumsi rapat RT", 150_000m, "expense"),
            new(new DateOnly(2025, 7, 5), "Pemasukan", "Sumbangan warga", 250_000m, "income")
        };

        ViewData["Title"] = "Buku Kas";
        return View(new AdminCashbookViewModel(transactions));
    }

    public IActionResult PelayananSurat()
    {
        AdminLetterSubmission[] submissions =
        [
            new(1, new DateOnly(2025, 7, 24), "Siti Aminah", "SKTM", "revision", ["KTP.pdf", "KK.pdf"], "Mohon unggah surat keterangan dari RT."),
            new(2, new DateOnly(2025, 7, 23), "Budi Santoso", "Surat Keterangan Domisili", "processing", ["KTP.pdf", "KK.pdf"]),
            new(3, new DateOnly(2025, 7, 22), "Rina Wulandari", "Surat Pengantar Nikah", "complete", ["KTP.pdf", "KK.pdf"]),
            new(4, new DateOnly(2025, 7, 21), "Ratna Dewi", "Surat Keterangan Usaha", "pending", ["KTP.pdf"]),
            new(5, new DateOnly(2025, 7, 20), "Ahmad Fauzi", "Surat Pengantar Kelahiran", "complete", ["KTP.pdf", "KK.pdf", "Surat Keterangan Lahir.pdf"])
        ];

        return View(submissions);
    }

    public IActionResult JanjiTemu()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        AdminAppointment[] appointments =
        [
            new(1, "Siti Aminah", today.AddDays(2), new TimeOnly(10, 0), "Balai RT",
                "Konsultasi persyaratan surat keterangan usaha.", "pending"),
            new(2, "Budi Santoso", today.AddDays(3), new TimeOnly(13, 30), "Pos RT",
                "Koordinasi kegiatan kerja bakti.", "approved", "Silakan datang 10 menit sebelum jadwal."),
            new(3, "Rina Wulandari", today.AddDays(-2), new TimeOnly(15, 0), "Balai RT",
                "Menindaklanjuti perubahan data keluarga.", "complete"),
            new(4, "Ahmad Fauzi", today.AddDays(4), new TimeOnly(11, 0), "Pos RT",
                "Membahas penggunaan fasilitas bersama.", "pending")
        ];

        return View(appointments);
    }

    public IActionResult Pengaturan() => View();
}
