using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> JanjiTemu(CancellationToken cancellationToken) =>
        View(await db.Appointments.AsNoTracking().Include(x => x.User).ThenInclude(x => x.Resident)
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ToListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> UbahJanjiTemu(int id, CancellationToken cancellationToken)
    {
        var item = await db.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : View(new AppointmentReviewForm
        { Id = item.Id, Date = item.Date, Time = item.Time, Status = item.Status, OriginalStatus = item.Status });
    }

    [HttpPost]
    public async Task<IActionResult> UbahJanjiTemu(AppointmentReviewForm form, CancellationToken cancellationToken)
    {
        var item = await db.Appointments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == form.Id, cancellationToken);
        if (item is null) return NotFound();
        if (item.Status is "complete" or "rejected" || item.Status != form.OriginalStatus)
            return Conflict("Pengajuan sudah diperbarui atau telah ditutup. Muat ulang daftar janji temu.");
        if (form.Status == "complete" && (item.Status != "approved" || form.Date != item.Date || form.Time != item.Time))
            ModelState.AddModelError("", "Hanya janji terjadwal yang dapat diselesaikan; pertahankan jadwalnya.");
        if (form.Status == "complete" && item.Date.ToDateTime(item.Time) > DateTime.UtcNow.AddHours(7))
            ModelState.AddModelError("", "Pertemuan belum waktunya berlangsung.");
        if (form.Date is { } date && form.Time is { } time && form.Status is "pending" or "approved" && date.ToDateTime(time) <= DateTime.UtcNow.AddHours(7))
            ModelState.AddModelError("", "Jadwal yang diajukan atau disetujui harus setelah waktu sekarang (WIB).");
        if (!ModelState.IsValid) return View(form);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var changed = await db.Appointments.Where(x => x.Id == form.Id && x.Status == form.OriginalStatus)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Date, form.Date!.Value).SetProperty(x => x.Time, form.Time!.Value)
                    .SetProperty(x => x.Status, form.Status), cancellationToken);
            if (changed == 0) return Conflict("Pengajuan sudah berubah. Muat ulang halaman.");
            var residentId = await db.Users.Where(x => x.Id == item.UserId).Select(x => x.ResidentId).SingleAsync(cancellationToken);
            if (residentId is not null) db.Notifications.Add(Notice.Resident("appointments", "Pembaruan janji temu", "Jadwal atau status janji temu Anda telah diperbarui.", "/Warga/JanjiTemu", residentId));
            await db.SaveChangesAsync(cancellationToken); await transaction.CommitAsync(cancellationToken);
        }
        catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 2601 or 2627)
        {
            ModelState.AddModelError("", "Jadwal berbenturan dengan pertemuan yang sudah disetujui atau pengajuan aktif warga ini.");
            return View(form);
        }
        TempData["AdminMessage"] = "Tindak lanjut janji temu tersimpan.";
        return RedirectToAction(nameof(JanjiTemu));
    }
}
