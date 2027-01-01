using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;
using SiWarga.Security;
using SiWarga.Services;

namespace SiWarga.Controllers;

public sealed partial class AccountController
{
    [Authorize, HttpGet]
    public async Task<IActionResult> Pengaturan([FromServices] AccountExperienceService experience, CancellationToken ct)
    {
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        var profile = await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == account.Id, ct);
        return View(ProfileValues(new ProfileForm { DisplayName = profile?.DisplayName ?? account.Resident?.Name ?? account.Username,
            Email = account.Email, Phone = profile?.Phone ?? account.Resident?.Phone,
            OriginalVersion = profile is null ? "" : Convert.ToBase64String(profile.Version) }, account, profile));
    }

    private ProfileForm ProfileValues(ProfileForm form, UserAccount account, UserProfile? profile)
    {
        Response.Headers.CacheControl = "no-store";
        form.Username = account.Username; form.Role = account.Role.Name; form.HasPhoto = profile?.PhotoPath is not null;
        ViewData["StaffLayout"] = account.Role.Name != AccountRoles.Resident;
        return form;
    }

    [Authorize, HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Pengaturan(ProfileForm form, [FromServices] AccountExperienceService experience, [FromServices] PhotoStorage storage, CancellationToken ct)
    {
        var current = await experience.Account(User, ct); if (current is null) return Forbid();
        // Phone formatting is normalized before re-validating this form.
        form.Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : AccountInputRules.NormalizePhone(form.Phone);
        ModelState.Remove(nameof(form.Phone)); TryValidateModel(form);
        if (current.ResidentId is not null && form.Phone is null) ModelState.AddModelError(nameof(form.Phone), "Masukkan nomor telepon.");
        if (string.IsNullOrWhiteSpace(form.DisplayName)) ModelState.AddModelError(nameof(form.DisplayName), "Masukkan nama tampilan.");
        if (form.Photo is not null && form.RemovePhoto) ModelState.AddModelError(nameof(form.Photo), "Pilih mengganti atau menghapus foto, bukan keduanya.");
        var email = (form.Email ?? "").Trim().ToLowerInvariant();
        if (email != current.Email && (string.IsNullOrEmpty(form.CurrentPassword) || passwords.VerifyHashedPassword(current, current.PasswordHash, form.CurrentPassword) == PasswordVerificationResult.Failed))
            ModelState.AddModelError(nameof(form.CurrentPassword), "Masukkan kata sandi saat ini untuk mengubah email.");
        var existing = await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == current.Id, ct);
        if (await db.Users.AnyAsync(x => x.Email == email && x.Id != current.Id, ct)) ModelState.AddModelError(nameof(form.Email), "Email sudah digunakan.");
        if (!ModelState.IsValid) return View(ProfileValues(form, current, existing));
        string? newPath = null; var saved = false; string? oldPath = null;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var account = await db.Users.FromSqlInterpolated($"SELECT * FROM [users] WITH (UPDLOCK,HOLDLOCK) WHERE [id_user]={current.Id}").SingleAsync(ct);
            var profile = await db.UserProfiles.SingleOrDefaultAsync(x => x.UserId == current.Id, ct);
            if ((profile is null ? "" : Convert.ToBase64String(profile.Version)) != (form.OriginalVersion ?? ""))
                return Conflict("Profil sudah berubah. Muat ulang pengaturan sebelum menyimpan.");
            oldPath = profile?.PhotoPath;
            if (form.Photo is not null) newPath = await storage.SaveAsync(form.Photo, ct);
            if (profile is null) { profile = new UserProfile { UserId = account.Id }; db.UserProfiles.Add(profile); }
            profile.DisplayName = form.DisplayName.Trim(); profile.Phone = form.Phone;
            profile.PhotoPath = form.RemovePhoto ? null : newPath ?? oldPath;
            account.Email = email;
            if (account.ResidentId is { } residentId && form.Phone is not null)
                await db.Residents.Where(x => x.Id == residentId).ExecuteUpdateAsync(s => s.SetProperty(x => x.Phone, form.Phone), ct);
            await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); saved = true;
        }
        catch (InvalidDataException exception) { ModelState.AddModelError(nameof(form.Photo), exception.Message); return View(ProfileValues(form, current, existing)); }
        catch (DbUpdateConcurrencyException) { return Conflict("Profil sudah berubah. Muat ulang pengaturan sebelum menyimpan."); }
        catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception)) { ModelState.AddModelError(nameof(form.Email), "Email sudah digunakan atau profil telah berubah. Muat ulang halaman."); return View(ProfileValues(form, current, existing)); }
        finally { if (!saved && newPath is not null) storage.Delete(newPath); }
        if (saved && oldPath is not null && (newPath is not null || form.RemovePhoto)) storage.Delete(oldPath);
        TempData["ProfileMessage"] = "Pengaturan akun tersimpan.";
        return RedirectToAction(nameof(Pengaturan));
    }

    [Authorize, HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Avatar([FromServices] AccountExperienceService experience, [FromServices] PhotoStorage storage, CancellationToken ct)
    {
        var account = await experience.Account(User, ct); if (account is null) return Forbid();
        var name = await db.UserProfiles.Where(x => x.UserId == account.Id).Select(x => x.PhotoPath).SingleOrDefaultAsync(ct);
        var path = name is null ? null : storage.GetPhotoPath(name); if (path is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
    }

    [Authorize(Roles = AccountRoles.Admin + "," + AccountRoles.Superadmin), HttpGet]
    public IActionResult Teknis() => View();
}
