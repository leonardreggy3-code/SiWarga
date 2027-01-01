using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> DataBansos(CancellationToken cancellationToken)
    {
        var programs = await db.SocialAidPrograms.AsNoTracking()
            .OrderByDescending(x => x.DistributionDate).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
        var recipients = await db.SocialAidRecipients.AsNoTracking().Include(x => x.Aid).Include(x => x.Resident)
            .OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
        return View(new SocialAidAdminViewModel(programs, recipients));
    }

    [HttpGet]
    public async Task<IActionResult> UbahBansos(int? id, CancellationToken cancellationToken)
    {
        if (id is null) return View(new SocialAidForm());
        var form = await db.SocialAidPrograms.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new SocialAidForm
            {
                Id = x.Id, Name = x.Name, Description = x.Description, DistributionDate = x.DistributionDate
            }).SingleOrDefaultAsync(cancellationToken);
        return form is null ? NotFound() : View(form);
    }

    [HttpPost]
    public async Task<IActionResult> UbahBansos(SocialAidForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);
        var aid = form.Id == 0 ? new SocialAid()
            : await db.SocialAidPrograms.SingleOrDefaultAsync(x => x.Id == form.Id, cancellationToken);
        if (aid is null) return NotFound();
        aid.Name = form.Name.Trim();
        aid.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        aid.DistributionDate = form.DistributionDate;
        if (form.Id == 0) db.SocialAidPrograms.Add(aid);
        await db.SaveChangesAsync(cancellationToken);
        TempData["AdminMessage"] = "Program bansos tersimpan.";
        return RedirectToAction(nameof(DataBansos));
    }

    [HttpGet]
    public async Task<IActionResult> UbahPenerimaBansos(int? id, CancellationToken cancellationToken)
    {
        var form = id is null ? new SocialAidRecipientForm()
            : await db.SocialAidRecipients.AsNoTracking().Where(x => x.Id == id)
                .Select(x => new SocialAidRecipientForm
                {
                    Id = x.Id, AidId = x.AidId, ResidentId = x.ResidentId, Status = x.Status
                }).SingleOrDefaultAsync(cancellationToken);
        if (form is null) return NotFound();
        await LoadRecipientChoices(form, cancellationToken);
        return View(form);
    }

    [HttpPost]
    public async Task<IActionResult> UbahPenerimaBansos(SocialAidRecipientForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadRecipientChoices(form, cancellationToken);
            return View(form);
        }

        var recipient = form.Id == 0 ? new SocialAidRecipient()
            : await db.SocialAidRecipients.SingleOrDefaultAsync(x => x.Id == form.Id, cancellationToken);
        if (recipient is null) return NotFound();
        if (!await db.SocialAidPrograms.AnyAsync(x => x.Id == form.AidId, cancellationToken))
            ModelState.AddModelError(nameof(form.AidId), "Program bansos tidak ditemukan.");
        if (!await db.Residents.AnyAsync(x => x.Id == form.ResidentId &&
                (x.Status == ResidentStatus.Active || x.Id == recipient.ResidentId), cancellationToken))
            ModelState.AddModelError(nameof(form.ResidentId), "Pilih warga aktif yang terdaftar.");
        if (await db.SocialAidRecipients.AnyAsync(x => x.AidId == form.AidId &&
                x.ResidentId == form.ResidentId && x.Id != form.Id, cancellationToken))
            ModelState.AddModelError(nameof(form.ResidentId), "Warga sudah terdaftar pada program ini. Ubah data penerima yang sudah ada.");
        if (!ModelState.IsValid)
        {
            await LoadRecipientChoices(form, cancellationToken);
            return View(form);
        }

        recipient.AidId = form.AidId;
        recipient.ResidentId = form.ResidentId;
        recipient.Status = form.Status;
        if (form.Id == 0) db.SocialAidRecipients.Add(recipient);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception))
        {
            ModelState.AddModelError(nameof(form.ResidentId), "Warga sudah terdaftar pada program ini.");
            await LoadRecipientChoices(form, cancellationToken);
            return View(form);
        }

        TempData["AdminMessage"] = "Data penerima bansos tersimpan.";
        return RedirectToAction(nameof(DataBansos));
    }

    private async Task LoadRecipientChoices(SocialAidRecipientForm form, CancellationToken cancellationToken)
    {
        // Existing inactive residents remain selectable only for their own saved record.
        var savedResidentId = form.Id == 0 ? (int?)null : await db.SocialAidRecipients
            .Where(x => x.Id == form.Id).Select(x => (int?)x.ResidentId).SingleOrDefaultAsync(cancellationToken);
        form.Programs = await db.SocialAidPrograms.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name + " (#" + x.Id + ")", x.Id.ToString())).ToListAsync(cancellationToken);
        form.Residents = await db.Residents.AsNoTracking()
            .Where(x => x.Status == ResidentStatus.Active || x.Id == savedResidentId).OrderBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name + " — " + x.Nik, x.Id.ToString())).ToListAsync(cancellationToken);
    }
}
