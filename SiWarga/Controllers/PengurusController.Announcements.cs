using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> Pengumuman(string? cari, CancellationToken cancellationToken)
    {
        var announcements = db.LatestAnnouncements();
        if (!string.IsNullOrWhiteSpace(cari))
        {
            var search = cari.Trim();
            announcements = announcements.Where(item => item.Title.Contains(search) || item.Body.Contains(search));
        }

        ViewData["AnnouncementSearch"] = cari;
        return View(await announcements.ToListAsync(cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> UbahPengumuman(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return View(new AnnouncementForm { PublishedOn = JakartaToday() });
        }

        var announcement = await db.Announcements.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return announcement is null ? NotFound() : View(new AnnouncementForm
        {
            Id = announcement.Id,
            Title = announcement.Title,
            Body = announcement.Body,
            PublishedOn = DateOnly.FromDateTime(announcement.PublishedOn)
        });
    }

    [HttpPost]
    public async Task<IActionResult> UbahPengumuman(AnnouncementForm form, CancellationToken cancellationToken)
    {
        if (form.PublishedOn is { } date && (date < new DateOnly(1753, 1, 1) || date > JakartaToday()))
        {
            ModelState.AddModelError(nameof(form.PublishedOn), "Tanggal pengumuman harus antara 1 Januari 1753 dan hari ini.");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var title = form.Title.Trim();
        var body = form.Body.Trim();
        var publishedOn = form.PublishedOn!.Value.ToDateTime(TimeOnly.MinValue);
        if (form.Id == 0)
        {
            db.Announcements.Add(new Announcement { Title = title, Body = body, PublishedOn = publishedOn });
            await db.SaveChangesAsync(cancellationToken);
            TempData["AdminMessage"] = "Pengumuman diterbitkan.";
        }
        else
        {
            var updated = await db.Announcements.Where(item => item.Id == form.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.Title, title)
                    .SetProperty(item => item.Body, body)
                    .SetProperty(item => item.PublishedOn, publishedOn), cancellationToken);
            if (updated == 0)
            {
                return NotFound();
            }

            db.Notifications.AddRange(Notice.Resident("announcements", "Pengumuman diperbarui", "Pengurus memperbarui informasi pengumuman warga.", "/Warga/Pengumuman"),
                Notice.Staff("announcements", "Pengumuman diperbarui", "Ada perubahan pada informasi pengumuman warga.", "/Pengurus/Pengumuman"));
            await db.SaveChangesAsync(cancellationToken);
            TempData["AdminMessage"] = "Perubahan pengumuman tersimpan.";
        }

        await transaction.CommitAsync(cancellationToken);
        return RedirectToAction(nameof(Pengumuman));
    }

    [HttpGet]
    public async Task<IActionResult> HapusPengumuman(int id, CancellationToken cancellationToken)
    {
        var announcement = await db.Announcements.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        return announcement is null ? NotFound() : View(announcement);
    }

    [HttpPost, ActionName(nameof(HapusPengumuman))]
    public async Task<IActionResult> KonfirmasiHapusPengumuman(int id, CancellationToken cancellationToken)
    {
        var deleted = await db.Announcements.Where(item => item.Id == id).ExecuteDeleteAsync(cancellationToken);
        TempData["AdminMessage"] = deleted > 0 ? "Pengumuman dihapus." : "Pengumuman sudah dihapus.";
        return RedirectToAction(nameof(Pengumuman));
    }

    private static DateOnly JakartaToday() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
}
