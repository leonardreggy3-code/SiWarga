using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> VerifikasiAkun(string status = AccountStatus.Pending, CancellationToken cancellationToken = default)
    {
        if (status is not (AccountStatus.Pending or AccountStatus.Approved or AccountStatus.Rejected))
        {
            status = AccountStatus.Pending;
        }

        ViewData["ReviewStatus"] = status;
        var rows = await db.Users.AsNoTracking()
            .Where(x => x.Role.Name == AccountRoles.Resident && x.Resident != null && x.Status == status)
            .OrderByDescending(x => x.Id)
            .Select(x => new AccountReviewRow(x.Id, x.Username, x.Email, x.Resident!.Name, x.Resident.Nik,
                x.Resident.Address, x.Resident.Phone, x.Status))
            .ToListAsync(cancellationToken);
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> PutuskanAkun(int id, string keputusan, CancellationToken cancellationToken)
    {
        if (keputusan is not (AccountStatus.Approved or AccountStatus.Rejected))
        {
            return BadRequest();
        }

        var residentId = await db.Users.AsNoTracking()
            .Where(x => x.Id == id && x.Role.Name == AccountRoles.Resident)
            .Select(x => x.ResidentId)
            .SingleOrDefaultAsync(cancellationToken);
        if (residentId is null)
        {
            return NotFound();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var pending = db.Users.Where(x => x.Id == id && x.Status == AccountStatus.Pending);
        if (keputusan == AccountStatus.Approved)
        {
            pending = pending.Where(x => x.Resident!.Status != ResidentStatus.Inactive);
        }

        var updated = await pending.ExecuteUpdateAsync(
            setters => setters.SetProperty(x => x.Status, keputusan), cancellationToken);
        if (updated != 1)
        {
            TempData["AdminMessage"] = "Pendaftaran sudah diproses atau data warga sedang nonaktif.";
            return RedirectToAction(nameof(VerifikasiAkun));
        }

        if (keputusan == AccountStatus.Approved)
        {
            await db.Residents.Where(x => x.Id == residentId && x.Status == ResidentStatus.Pending)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ResidentStatus.Active), cancellationToken);
        }

        db.Notifications.Add(Notice.Resident("accounts", "Pembaruan verifikasi akun", keputusan == AccountStatus.Approved ? "Akun warga Anda telah disetujui." : "Pendaftaran akun belum disetujui.", "/Account/Pengaturan", residentId));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["AdminMessage"] = keputusan == AccountStatus.Approved ? "Akun warga disetujui." : "Pendaftaran akun ditolak.";
        return RedirectToAction(nameof(VerifikasiAkun), new { status = keputusan });
    }

    [HttpGet]
    public async Task<IActionResult> DataPenduduk(string? cari, CancellationToken cancellationToken)
    {
        var residents = db.Residents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(cari))
        {
            var term = cari.Trim();
            residents = residents.Where(x => x.Name.Contains(term) || x.Nik.Contains(term));
        }

        ViewData["Search"] = cari;
        return View(await residents.OrderBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> UbahPenduduk(int? id, CancellationToken cancellationToken)
    {
        if (id is null)
        {
            return View(new ResidentEditorForm());
        }

        var form = await db.Residents.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new ResidentEditorForm
            {
                Id = x.Id, Nik = x.Nik, Name = x.Name, Address = x.Address,
                Phone = x.Phone, BirthDate = x.BirthDate, Status = x.Status
            }).SingleOrDefaultAsync(cancellationToken);
        return form is null ? NotFound() : View(form);
    }

    [HttpPost]
    public async Task<IActionResult> UbahPenduduk(ResidentEditorForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var resident = form.Id == 0
            ? new Resident()
            : await db.Residents.SingleOrDefaultAsync(x => x.Id == form.Id, cancellationToken);
        if (resident is null)
        {
            return NotFound();
        }

        if (await db.Residents.AnyAsync(x => x.Nik == form.Nik && x.Id != form.Id, cancellationToken))
        {
            ModelState.AddModelError(nameof(form.Nik), "NIK sudah terdaftar.");
            return View(form);
        }

        resident.Nik = form.Nik;
        resident.Name = form.Name.Trim();
        resident.Address = form.Address.Trim();
        resident.Phone = form.Phone.Trim();
        resident.BirthDate = form.BirthDate!.Value;
        resident.Status = form.Status;
        if (form.Id == 0)
        {
            db.Residents.Add(resident);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception))
        {
            ModelState.AddModelError(nameof(form.Nik), "NIK sudah terdaftar.");
            return View(form);
        }

        TempData["AdminMessage"] = "Data penduduk tersimpan.";
        return RedirectToAction(nameof(DataPenduduk));
    }
}
