using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SiWarga.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using SiWarga.Controllers;
using System.Reflection;
using System.Security.Claims;

var options = new DbContextOptionsBuilder<SiWargaDbContext>()
    .UseSqlServer("Server=.;Database=SiWargaSchemaCheck;Integrated Security=True")
    .Options;
using var db = new SiWargaDbContext(options);

if (db.Database.HasPendingModelChanges())
{
    throw new InvalidOperationException("The SQL Server model differs from the initial migration snapshot.");
}

var sql = db.GetService<IMigrator>().GenerateScript();
var announcementUpgrade = db.GetService<IMigrator>().GenerateScript("20261228000100_AccountsAndResidents", "20261228000200_Announcements");
if (!announcementUpgrade.Contains("CREATE TABLE [pengumuman]", StringComparison.Ordinal) ||
    !announcementUpgrade.Contains("[id_pengumuman] int NOT NULL IDENTITY", StringComparison.Ordinal) ||
    !announcementUpgrade.Contains("[judul] varchar(150) NOT NULL", StringComparison.Ordinal) ||
    !announcementUpgrade.Contains("[isi] varchar(max) NOT NULL", StringComparison.Ordinal) ||
    !announcementUpgrade.Contains("[tanggal_pengumuman] datetime NOT NULL", StringComparison.Ordinal) ||
    new[] { "[roles]", "[warga]", "[users]" }.Any(table => announcementUpgrade.Contains(table, StringComparison.Ordinal)))
{
    throw new InvalidOperationException("The announcement upgrade must add the SDD table without changing account tables.");
}

var roles = sql.IndexOf("CREATE TABLE [roles]", StringComparison.Ordinal);
var aidUpgrade = db.GetService<IMigrator>().GenerateScript("20261228000200_Announcements", "20261229000100_SocialAid");
if (!aidUpgrade.Contains("CREATE TABLE [bansos]", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("[nama_bansos] varchar(100) NOT NULL", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("[deskripsi] varchar(max) NULL", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("[tanggal_bansos] date NULL", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("CREATE TABLE [penerima_bansos]", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("FOREIGN KEY ([id_warga]) REFERENCES [warga] ([id_warga])", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("FOREIGN KEY ([id_bansos]) REFERENCES [bansos] ([id_bansos])", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("[status] varchar(30) NOT NULL", StringComparison.Ordinal) ||
    !aidUpgrade.Contains("CREATE UNIQUE INDEX [IX_penerima_bansos_id_bansos_id_warga]", StringComparison.Ordinal) ||
    aidUpgrade.Contains("DROP TABLE", StringComparison.Ordinal) ||
    aidUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal))
{
    throw new InvalidOperationException("Bansos migration must match SDD and preserve existing tables.");
}

var residents = sql.IndexOf("CREATE TABLE [warga]", StringComparison.Ordinal);
var galleryUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000100_SocialAid", "20261229000200_GalleryLocations");
foreach (var fragment in new[]
{
    "CREATE TABLE [galeri]", "[id_galeri] int NOT NULL IDENTITY", "[judul] varchar(100) NOT NULL",
    "[deskripsi] varchar(max) NULL", "[path_foto] varchar(255) NOT NULL", "[tanggal_galeri] datetime NOT NULL",
    "CREATE TABLE [denah_lokasi]", "[id_lokasi] int NOT NULL IDENTITY", "[nama_lokasi] varchar(100) NOT NULL",
    "[kategori] varchar(50) NOT NULL"
})
{
    if (!galleryUpgrade.Contains(fragment, StringComparison.Ordinal))
        throw new InvalidOperationException("Gallery/location schema is missing " + fragment);
}
if (galleryUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || galleryUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Gallery migration must preserve existing tables.");

var users = sql.IndexOf("CREATE TABLE [users]", StringComparison.Ordinal);
var appointmentUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000200_GalleryLocations");
foreach (var fragment in new[] { "CREATE TABLE [janji_temu]", "[id_user] int NOT NULL", "[keperluan] varchar(max) NOT NULL",
    "[tanggal] date NOT NULL", "[waktu] time NOT NULL", "[status] varchar(30) NOT NULL",
    "FOREIGN KEY ([id_user]) REFERENCES [users] ([id_user])" })
    if (!appointmentUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing appointment schema: " + fragment);
if (appointmentUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || appointmentUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Appointments migration changed existing tables.");
if (roles < 0 || residents < 0 || users <= Math.Max(roles, residents) ||
    !sql.Contains("FOREIGN KEY ([id_role]) REFERENCES [roles] ([id_role])", StringComparison.Ordinal) ||
    !sql.Contains("FOREIGN KEY ([id_warga]) REFERENCES [warga] ([id_warga])", StringComparison.Ordinal) ||
    !sql.Contains("[id_warga] int NULL", StringComparison.Ordinal) ||
    !sql.Contains("[password] varchar(100) NOT NULL", StringComparison.Ordinal))
{
    throw new InvalidOperationException("The generated SQL does not match the account and resident relationships.");
}

var account = new UserAccount { Username = "schema-check" };
var hasher = new PasswordHasher<UserAccount>();
const string testPassword = "schema check password only";
var hash = hasher.HashPassword(account, testPassword);
if (hash.Length > 100 || hash.Contains(testPassword, StringComparison.Ordinal) ||
    hasher.VerifyHashedPassword(account, hash, testPassword) == PasswordVerificationResult.Failed ||
    hasher.VerifyHashedPassword(account, hash, "incorrect") != PasswordVerificationResult.Failed)
{
    throw new InvalidOperationException("The password hash must fit the SDD column and reject wrong passwords.");
}

Console.WriteLine("SQL Server migrations, relationships, and password hash checks passed.");

// Check the active ASP.NET authorization policies for every seeded role without needing SQL login.
var services = new ServiceCollection();
services.AddLogging();
services.AddAuthorization();
using var authorizationServices = services.BuildServiceProvider();
var policyProvider = authorizationServices.GetRequiredService<IAuthorizationPolicyProvider>();
var authorization = authorizationServices.GetRequiredService<IAuthorizationService>();
foreach (var controller in new[] { typeof(PengurusController), typeof(WargaController), typeof(MediaController) })
{
    var policy = await AuthorizationPolicy.CombineAsync(policyProvider, controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
        ?? throw new InvalidOperationException("Controller is missing authorization: " + controller.Name);
    foreach (var roleName in new[] { AccountRoles.Admin, AccountRoles.Resident, AccountRoles.Treasurer, AccountRoles.Superadmin, "" })
    {
        var identity = roleName.Length == 0 ? new ClaimsIdentity()
            : new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, roleName) }, "policy-test");
        var permitted = (await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), null, policy)).Succeeded;
        var expected = controller == typeof(PengurusController) ? roleName == AccountRoles.Admin
            : controller == typeof(WargaController) ? roleName == AccountRoles.Resident
            : roleName is AccountRoles.Resident or AccountRoles.Admin;
        if (permitted != expected)
            throw new InvalidOperationException($"Unexpected access for {roleName} to {controller.Name}.");
    }
}
Console.WriteLine("ASP.NET authorization checks passed for Warga, Admin RT, Bendahara RT, Superadmin and anonymous users.");
