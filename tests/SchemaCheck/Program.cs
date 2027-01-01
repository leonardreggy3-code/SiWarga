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
var appointmentUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000200_GalleryLocations", "20261229000300_Appointments");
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

var cashUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000300_Appointments", "20261229000400_CashTransactions");
foreach (var fragment in new[] { "CREATE TABLE [kas_transaksi]", "[id_transaksi] int NOT NULL IDENTITY",
    "[id_user] int NULL", "[jenis] varchar(20) NOT NULL", "[kategori] varchar(100) NOT NULL",
    "[nominal] decimal(12,2) NOT NULL", "[tanggal] date NOT NULL", "[keterangan] varchar(max) NULL",
    "[bukti_transaksi] varchar(256) NULL", "FOREIGN KEY ([id_user]) REFERENCES [users] ([id_user])" })
    if (!cashUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing cash schema: " + fragment);
if (cashUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || cashUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Cash migration changed existing tables.");
var letterUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000400_CashTransactions", "20261229000500_Letters");
foreach (var fragment in new[] { "CREATE TABLE [jenis_surat]", "[id_jenis_surat] int NOT NULL IDENTITY",
    "[nama_surat] varchar(100) NOT NULL", "[deskripsi] varchar(max) NULL",
    "CREATE TABLE [permohonan_surat]", "[id_permohonan] int NOT NULL IDENTITY", "[id_warga] int NOT NULL",
    "[id_jenis_surat] int NOT NULL", "[keperluan] varchar(max) NOT NULL", "[nomor_surat] varchar(50) NULL",
    "[tanggal_pengajuan] datetime NOT NULL", "[status] varchar(256) NOT NULL",
    "CREATE TABLE [dokumen_surat]", "[id_dokumen] int NOT NULL IDENTITY", "[id_permohonan] int NOT NULL",
    "[nama_file] varchar(150) NOT NULL", "[path_file] varchar(255) NOT NULL", "[tanggal_upload] datetime NOT NULL",
    "FOREIGN KEY ([id_warga]) REFERENCES [warga] ([id_warga])",
    "FOREIGN KEY ([id_jenis_surat]) REFERENCES [jenis_surat] ([id_jenis_surat])",
    "FOREIGN KEY ([id_permohonan]) REFERENCES [permohonan_surat] ([id_permohonan])" })
    if (!letterUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing letter schema: " + fragment);
if (letterUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || letterUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Letters migration changed existing tables.");
var inventoryUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000500_Letters", "20261229000600_Inventory");
foreach (var fragment in new[] { "CREATE TABLE [inventaris]", "[id_barang] int NOT NULL IDENTITY",
    "[nama_barang] varchar(100) NOT NULL", "[jumlah] int NOT NULL", "[status] varchar(50) NOT NULL", "[keterangan] varchar(max) NULL",
    "CREATE TABLE [peminjaman_inventaris]", "[id_peminjaman] int NOT NULL IDENTITY", "[id_warga] int NOT NULL",
    "[jumlah_pinjam] int NOT NULL", "[tanggal_pinjam] date NOT NULL", "[tanggal_kembali] date NULL", "[status] varchar(30) NOT NULL",
    "FOREIGN KEY ([id_barang]) REFERENCES [inventaris] ([id_barang])", "FOREIGN KEY ([id_warga]) REFERENCES [warga] ([id_warga])",
    "CK_inventaris_jumlah", "CK_peminjaman_kembali" })
    if (!inventoryUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing inventory schema: " + fragment);
if (inventoryUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || inventoryUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Inventory migration changed existing tables.");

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
foreach (var controller in new[] { typeof(PengurusController), typeof(WargaController), typeof(MediaController), typeof(ChatController) })
{
    var policy = await AuthorizationPolicy.CombineAsync(policyProvider, controller.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
        ?? throw new InvalidOperationException("Controller is missing authorization: " + controller.Name);
    foreach (var roleName in new[] { AccountRoles.Admin, AccountRoles.Resident, AccountRoles.Treasurer, AccountRoles.Superadmin, AccountRoles.Inventory, AccountRoles.Secretary, "" })
    {
        var identity = roleName.Length == 0 ? new ClaimsIdentity()
            : new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, roleName) }, "policy-test");
        var permitted = (await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), null, policy)).Succeeded;
        var expected = controller == typeof(PengurusController) ? SiWarga.Security.StaffPermissions.IsStaff(roleName)
            : controller == typeof(WargaController) ? roleName == AccountRoles.Resident
            : controller == typeof(ChatController) ? roleName is AccountRoles.Resident or AccountRoles.Admin
            : roleName is AccountRoles.Resident or AccountRoles.Admin or AccountRoles.Secretary;
        if (permitted != expected)
            throw new InvalidOperationException($"Unexpected access for {roleName} to {controller.Name}.");
    }
}
Console.WriteLine("ASP.NET authorization checks passed for Warga, Admin RT, Bendahara RT, Superadmin and anonymous users.");

var experienceUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000600_Inventory", "20261229000700_AccountExperience");
foreach(var fragment in new[] { "CREATE TABLE [user_profiles]", "CREATE TABLE [app_notifications]", "CREATE TABLE [notification_reads]", "[version] rowversion NOT NULL", "[id_notification] bigint NOT NULL IDENTITY" })
    if(!experienceUpgrade.Contains(fragment,StringComparison.Ordinal)) throw new InvalidOperationException("Missing account experience schema: "+fragment);
if(experienceUpgrade.Contains("ALTER TABLE",StringComparison.Ordinal) || experienceUpgrade.Contains("DROP TABLE",StringComparison.Ordinal))
    throw new InvalidOperationException("Account experience upgrade changed the SDD tables.");
foreach(var role in new[] { AccountRoles.Admin, AccountRoles.Inventory, AccountRoles.Treasurer, AccountRoles.Secretary, AccountRoles.Superadmin, AccountRoles.Resident })
foreach(var module in SiWarga.Security.StaffPermissions.Modules)
{
    var expected=role==AccountRoles.Admin || (role==AccountRoles.Inventory && module=="inventory") || (role==AccountRoles.Treasurer && module=="cash") ||
        (role==AccountRoles.Superadmin && module=="technical") || (role==AccountRoles.Secretary && new[]{"accounts","residents","letters","appointments","aid","announcements","gallery","map"}.Contains(module));
    if(SiWarga.Security.StaffPermissions.Allows(role,module)!=expected) throw new InvalidOperationException("Unexpected module permission.");
}
Console.WriteLine("Profile/notification schema and six-role module permission matrix passed.");

var pdfUpgrade = db.GetService<IMigrator>().GenerateScript("20261229000700_AccountExperience", "20261230000100_LetterPdf");
foreach (var fragment in new[] { "CREATE TABLE [letter_issues]", "[id_permohonan] int NOT NULL", "[issued_at] datetime2 NOT NULL", "[pdf] varbinary(max) NOT NULL",
    "FOREIGN KEY ([id_permohonan]) REFERENCES [permohonan_surat] ([id_permohonan])" })
    if (!pdfUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing issued PDF schema: " + fragment);
if (pdfUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || pdfUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("PDF migration must preserve existing operational tables.");
if (SiWarga.Security.StaffPermissions.ModuleForAction("SuratPdf") != "letters" ||
    SiWarga.Security.StaffPermissions.ModuleForAction("TerbitkanPdf") != "letters")
    throw new InvalidOperationException("New PDF routes must use the letter module permissions.");
Console.WriteLine("Issued PDF schema and route permissions passed.");

if (SiWarga.Security.StaffPermissions.ModuleForAction("SapaPakRt") != "chat" ||
    !SiWarga.Security.StaffPermissions.Allows(AccountRoles.Admin, "chat") ||
    SiWarga.Security.StaffPermissions.Allows(AccountRoles.Secretary, "chat"))
    throw new InvalidOperationException("Sapa Pak RT must have its own Chairman-only module.");
var chatUpgrade = db.GetService<IMigrator>().GenerateScript("20261230000100_LetterPdf", "20270101000100_SapaChat");
foreach (var fragment in new[] { "CREATE TABLE [chat_conversations]", "CREATE TABLE [chat_messages]", "CREATE TABLE [chat_reads]" })
    if (!chatUpgrade.Contains(fragment, StringComparison.Ordinal)) throw new InvalidOperationException("Missing chat table: " + fragment);
if (chatUpgrade.Contains("ALTER TABLE", StringComparison.Ordinal) || chatUpgrade.Contains("DROP TABLE", StringComparison.Ordinal))
    throw new InvalidOperationException("Chat migration must preserve existing operational data.");
Console.WriteLine("Separate chat schema and Chairman-only module passed.");
