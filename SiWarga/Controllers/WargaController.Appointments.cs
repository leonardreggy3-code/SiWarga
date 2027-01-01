using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class WargaController
{
    [HttpGet]
    public async Task<IActionResult> JanjiTemu(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        return View(new ResidentAppointments(new AppointmentForm(), await OwnAppointments(userId).ToListAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<IActionResult> JanjiTemu(AppointmentForm form, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        if (!await db.Users.AnyAsync(x => x.Id == userId && x.Status == AccountStatus.Approved &&
                x.Role.Name == AccountRoles.Resident, cancellationToken)) return Forbid();
        if (form.Date is { } date && form.Time is { } time && date.ToDateTime(time) <= DateTime.UtcNow.AddHours(7))
            ModelState.AddModelError(nameof(form.Date), "Pilih jadwal setelah waktu sekarang (WIB).");
        if (ModelState.IsValid)
        {
            var item = new Appointment { UserId = userId, Purpose = form.Purpose.Trim(), Date = form.Date!.Value, Time = form.Time!.Value };
            db.Appointments.Add(item);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                TempData["AppointmentMessage"] = "Pengajuan tersimpan. Tunggu konfirmasi jadwal dari pengurus.";
                return RedirectToAction(nameof(JanjiTemu));
            }
            catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception))
            {
                db.Entry(item).State = EntityState.Detached;
                ModelState.AddModelError("", "Anda sudah memiliki pengajuan aktif pada jadwal ini.");
            }
        }
        return View(new ResidentAppointments(form, await OwnAppointments(userId).ToListAsync(cancellationToken)));
    }

    private IQueryable<Appointment> OwnAppointments(int userId) => db.Appointments.AsNoTracking()
        .Where(x => x.UserId == userId).OrderByDescending(x => x.Date).ThenByDescending(x => x.Time).ThenByDescending(x => x.Id);
}
