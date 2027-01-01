using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class PengurusController
{
    [HttpGet]
    public async Task<IActionResult> Dokumentasi(CancellationToken cancellationToken) =>
        View(await db.GalleryPhotos.AsNoTracking().OrderByDescending(x => x.TakenOn).ThenByDescending(x => x.Id).ToListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> UbahDokumentasi(int? id, CancellationToken cancellationToken)
    {
        if (id is null) return View(new GalleryForm { TakenOn = JakartaToday() });
        var photo = await db.GalleryPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return photo is null ? NotFound() : View(new GalleryForm
        {
            Id = photo.Id, Title = photo.Title, Description = photo.Description,
            TakenOn = DateOnly.FromDateTime(photo.TakenOn), HasPhoto = true
        });
    }

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> UbahDokumentasi(GalleryForm form, CancellationToken cancellationToken)
    {
        var existing = form.Id == 0 ? null : await db.GalleryPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == form.Id, cancellationToken);
        if (form.Id != 0 && existing is null) return NotFound();
        form.HasPhoto = existing is not null;
        if (form.Id == 0 && form.Photo is null) ModelState.AddModelError(nameof(form.Photo), "Pilih foto kegiatan.");
        if (form.TakenOn is { } date && (date < new DateOnly(1753, 1, 1) || date > JakartaToday()))
            ModelState.AddModelError(nameof(form.TakenOn), "Tanggal kegiatan harus antara 1 Januari 1753 dan hari ini.");
        if (!ModelState.IsValid) return View(form);
        string? newPath = null;
        if (form.Photo is not null)
        {
            try { newPath = await photoStorage.SaveAsync(form.Photo, cancellationToken); }
            catch (InvalidDataException exception) { ModelState.AddModelError(nameof(form.Photo), exception.Message); return View(form); }
        }
        var saved = false;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var title = form.Title.Trim();
            var description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
            var takenOn = form.TakenOn!.Value.ToDateTime(TimeOnly.MinValue);
            if (existing is null)
            {
                db.GalleryPhotos.Add(new GalleryPhoto { Title = title, Description = description, TakenOn = takenOn, PhotoPath = newPath! });
                await db.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var path = newPath ?? existing.PhotoPath;
                var changed = await db.GalleryPhotos.Where(x => x.Id == form.Id && x.PhotoPath == existing.PhotoPath)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Title, title).SetProperty(x => x.Description, description)
                        .SetProperty(x => x.TakenOn, takenOn).SetProperty(x => x.PhotoPath, path), cancellationToken);
                if (changed == 0) return Conflict("Foto sudah berubah atau dihapus. Muat ulang halaman sebelum menyimpan.");
                db.Notifications.AddRange(Notice.Resident("gallery", "Dokumentasi kegiatan diperbarui", "Pengurus memperbarui foto atau keterangan kegiatan.", "/Warga/DenahGaleri"),
                    Notice.Staff("gallery", "Dokumentasi kegiatan diperbarui", "Ada perubahan foto atau keterangan kegiatan.", "/Pengurus/Dokumentasi"));
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            saved = true;
        }
        finally { if (!saved && newPath is not null) photoStorage.Delete(newPath); }
        if (newPath is not null && existing is not null) photoStorage.Delete(existing.PhotoPath);
        TempData["AdminMessage"] = "Dokumentasi tersimpan dan dapat dilihat warga.";
        return RedirectToAction(nameof(Dokumentasi));
    }

    [HttpGet]
    public async Task<IActionResult> HapusDokumentasi(int id, CancellationToken cancellationToken)
    {
        var item = await db.GalleryPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : View("HapusKonten", new DeleteContentForm(item.Id, item.Title, nameof(HapusDokumentasi), nameof(Dokumentasi)));
    }

    [HttpPost, ActionName(nameof(HapusDokumentasi))]
    public async Task<IActionResult> KonfirmasiHapusDokumentasi(int id, CancellationToken cancellationToken)
    {
        var photo = await db.GalleryPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (photo is not null)
        {
            var deleted = await db.GalleryPhotos.Where(x => x.Id == id && x.PhotoPath == photo.PhotoPath).ExecuteDeleteAsync(cancellationToken);
            if (deleted == 0) return Conflict("Foto sudah berubah. Muat ulang halaman sebelum menghapus.");
            photoStorage.Delete(photo.PhotoPath);
        }
        TempData["AdminMessage"] = "Dokumentasi dihapus.";
        return RedirectToAction(nameof(Dokumentasi));
    }

    [HttpGet]
    public async Task<IActionResult> DenahRt(CancellationToken cancellationToken) =>
        View(await db.MapLocations.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken));

    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> GantiDenah(IFormFile? photo, CancellationToken cancellationToken)
    {
        if (photo is null) ModelState.AddModelError("Photo", "Pilih gambar denah.");
        if (ModelState.IsValid)
        {
            string? path = null;
            try
            {
                path = await photoStorage.SaveAsync(photo!, cancellationToken);
                photoStorage.ReplaceMap(path);
            }
            catch (InvalidDataException exception) { ModelState.AddModelError("Photo", exception.Message); }
            finally { if (path is not null) photoStorage.Delete(path); }
        }
        if (!ModelState.IsValid)
            return View("DenahRt", await db.MapLocations.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken));
        TempData["AdminMessage"] = "Gambar denah tersimpan dan dapat dilihat warga.";
        return RedirectToAction(nameof(DenahRt));
    }

    [HttpGet]
    public async Task<IActionResult> UbahLokasi(int? id, CancellationToken cancellationToken)
    {
        if (id is null) return View(new MapLocationForm());
        var item = await db.MapLocations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : View(new MapLocationForm { Id = item.Id, Name = item.Name, Category = item.Category, Description = item.Description });
    }

    [HttpPost]
    public async Task<IActionResult> UbahLokasi(MapLocationForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(form);
        var name = form.Name.Trim();
        var category = form.Category.Trim();
        var description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
        if (form.Id == 0)
        {
            db.MapLocations.Add(new MapLocation { Name = name, Category = category, Description = description });
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (await db.MapLocations.Where(x => x.Id == form.Id).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Name, name).SetProperty(x => x.Category, category).SetProperty(x => x.Description, description), cancellationToken) == 0)
            return NotFound();
        TempData["AdminMessage"] = "Lokasi tersimpan dan dapat dilihat warga.";
        return RedirectToAction(nameof(DenahRt));
    }

    [HttpGet]
    public async Task<IActionResult> HapusLokasi(int id, CancellationToken cancellationToken)
    {
        var item = await db.MapLocations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? NotFound() : View("HapusKonten", new DeleteContentForm(item.Id, item.Name, nameof(HapusLokasi), nameof(DenahRt)));
    }

    [HttpPost, ActionName(nameof(HapusLokasi))]
    public async Task<IActionResult> KonfirmasiHapusLokasi(int id, CancellationToken cancellationToken)
    {
        await db.MapLocations.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken);
        TempData["AdminMessage"] = "Lokasi dihapus.";
        return RedirectToAction(nameof(DenahRt));
    }
}
