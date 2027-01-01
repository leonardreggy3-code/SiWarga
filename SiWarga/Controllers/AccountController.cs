using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public sealed partial class AccountController(
    SiWargaDbContext db,
    IPasswordHasher<UserAccount> passwords,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) =>
        View(new LoginForm { ReturnUrl = returnUrl, LoginRole = returnUrl?.StartsWith("/Pengurus/", StringComparison.OrdinalIgnoreCase) == true ? "admin" : "warga" });

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var username = form.Username.Trim().ToLowerInvariant();
        var staffLogin = form.LoginRole == "admin";
        try
        {
            var account = await db.Users.Include(x => x.Role).Include(x => x.Resident)
                .SingleOrDefaultAsync(x => x.Username == username, cancellationToken);
            if (account is null || (staffLogin ? !SiWarga.Security.StaffPermissions.IsStaff(account.Role.Name) : account.Role.Name != AccountRoles.Resident) ||
                passwords.VerifyHashedPassword(account, account.PasswordHash, form.Password) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Username, kata sandi, atau peran tidak cocok.");
                return View(form);
            }

            if (account.Status != AccountStatus.Approved ||
                (account.Role.Name == AccountRoles.Resident && account.Resident?.Status != ResidentStatus.Active))
            {
                ModelState.AddModelError("", account.Status == AccountStatus.Pending
                    ? "Akun masih menunggu verifikasi Admin RT."
                    : "Akun belum aktif. Hubungi Admin RT.");
                return View(form);
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Resident?.Name ?? account.Username),
                new Claim(ClaimTypes.Role, account.Role.Name)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties
            {
                IsPersistent = form.RememberMe
            });

            if (Url.IsLocalUrl(form.ReturnUrl))
            {
                return LocalRedirect(form.ReturnUrl!);
            }

            return RedirectToAction("Dashboard", staffLogin ? "Pengurus" : "Warga");
        }
        catch (SqlException exception)
        {
            return DatabaseUnavailable(form, exception);
        }
    }

    [HttpGet]
    public IActionResult Daftar() => View(new RegistrationForm());

    [HttpPost]
    public async Task<IActionResult> CekPendaftaran(string? username, string? email, CancellationToken cancellationToken)
    {
        if (email is not null)
        {
            var emailError = AccountInputRules.EmailError(email);
            return Json(new { invalid = emailError is not null, message = emailError });
        }

        var usernameError = AccountInputRules.UsernameError(username);
        if (usernameError is not null)
        {
            return Json(new { invalid = true, message = usernameError });
        }

        try
        {
            var normalizedUsername = username!.ToLowerInvariant();
            var taken = await db.Users.AnyAsync(x => x.Username == normalizedUsername, cancellationToken);
            return Json(new
            {
                invalid = taken,
                message = taken ? "Username sudah digunakan." : "Username tersedia."
            });
        }
        catch (SqlException exception)
        {
            logger.LogWarning(exception, "Database akun tidak dapat diakses untuk mengecek username.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpPost]
    public async Task<IActionResult> Daftar(RegistrationForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        try
        {
            var username = form.Username.Trim().ToLowerInvariant();
            var email = form.Email.Trim().ToLowerInvariant();
            var conflicts = await db.Users
                .Where(x => x.Username == username || x.Email == email)
                .Select(x => new { Username = x.Username == username, Email = x.Email == email })
                .ToListAsync(cancellationToken);
            if (conflicts.Count > 0)
            {
                if (conflicts.Any(x => x.Username))
                {
                    ModelState.AddModelError(nameof(form.Username), "Username sudah digunakan.");
                }

                if (conflicts.Any(x => x.Email))
                {
                    ModelState.AddModelError(nameof(form.Email), "Email sudah digunakan.");
                }

                return View(form);
            }

            var resident = await db.Residents.SingleOrDefaultAsync(x => x.Nik == form.Nik, cancellationToken);
            if (resident is not null &&
                await db.Users.AnyAsync(x => x.ResidentId == resident.Id && x.Status != AccountStatus.Rejected, cancellationToken))
            {
                ModelState.AddModelError(nameof(form.Nik), "NIK sudah digunakan oleh akun yang terdaftar. Gunakan akun tersebut atau hubungi Admin RT untuk memeriksa statusnya.");
                return View(form);
            }

            var roleId = await db.Roles.Where(x => x.Name == AccountRoles.Resident)
                .Select(x => (int?)x.Id).SingleOrDefaultAsync(cancellationToken);
            if (roleId is null)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                ModelState.AddModelError("", "Database akun belum disiapkan.");
                return View(form);
            }

            var account = new UserAccount
            {
                Username = username,
                Email = email,
                RoleId = roleId.Value,
                Status = AccountStatus.Pending,
                Resident = resident ?? new Resident
                {
                    Nik = form.Nik,
                    Name = form.Name.Trim(),
                    Address = form.Address.Trim(),
                    Phone = form.Phone.Trim(),
                    BirthDate = form.BirthDate!.Value,
                    Status = ResidentStatus.Pending
                }
            };
            account.PasswordHash = passwords.HashPassword(account, form.Password);
            db.Users.Add(account);
            await db.SaveChangesAsync(cancellationToken);
            TempData["AccountMessage"] = resident is null
                ? "Pendaftaran tersimpan. Akun bisa dipakai setelah diverifikasi Admin RT."
                : "Pendaftaran tersimpan. NIK sudah ada pada data RT; data warga tetap mengikuti catatan RT. Akun menunggu verifikasi Admin RT.";
            return RedirectToAction(nameof(Login));
        }
        catch (DbUpdateException exception) when (SiWargaDbContext.IsDuplicate(exception))
        {
            ModelState.AddModelError("", "Username, email, atau NIK sudah digunakan.");
            return View(form);
        }
        catch (SqlException exception)
        {
            return DatabaseUnavailable(form, exception);
        }
        catch (DbUpdateException exception)
        {
            return DatabaseUnavailable(form, exception);
        }
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AksesDitolak() => StatusCode(StatusCodes.Status403Forbidden, "Akun ini tidak memiliki akses ke halaman tersebut.");

    private IActionResult DatabaseUnavailable(object form, Exception exception)
    {
        logger.LogWarning(exception, "Database akun SiWarga tidak dapat diakses.");
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        ModelState.AddModelError("", "Database SiWarga belum bisa diakses. Hubungi Admin RT.");
        return View(form);
    }
}
