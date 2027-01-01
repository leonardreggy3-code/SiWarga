using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Services;
using SiWarga.Security;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var setupDatabase = args.Contains("--setup-db");
var createAdmin = args.Contains("--create-admin");
var createSuperadmin = args.Contains("--create-superadmin");
if (createAdmin && createSuperadmin)
{
    Console.Error.WriteLine("Pilih hanya satu: --create-admin atau --create-superadmin.");
    Environment.ExitCode = 1;
    return;
}
args = args.Where(arg => arg is not "--setup-db" and not "--create-admin" and not "--create-superadmin").ToArray();
var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
}

builder.Services.AddDbContext<SiWargaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("SiWarga")));
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddSingleton<PhotoStorage>();
builder.Services.AddSingleton<LetterDocumentStorage>();
builder.Services.AddScoped<AccountExperienceService>();
builder.Services.AddScoped<SapaChatService>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(new { error = "Terlalu banyak pesan. Tunggu sebentar lalu coba lagi." }, ct);
    };
    options.AddPolicy("chat-send", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous", _ => new FixedWindowRateLimiterOptions
        { PermitLimit = 20, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});
builder.Services.Configure<LetterPdfOptions>(builder.Configuration.GetSection("Letters"));
builder.Services.AddSingleton<LetterPdfRenderer>();
if (builder.Environment.IsDevelopment() && builder.Configuration["DataProtection:KeyDirectory"] is { Length: > 0 } keyDirectory)
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
}

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AksesDitolak";
        options.Cookie.Name = ".SiWarga.Auth";
        options.Events.OnValidatePrincipal = async context =>
        {
            var db = context.HttpContext.RequestServices.GetRequiredService<SiWargaDbContext>();
            var id = int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
            var account = await db.Users.AsNoTracking().Include(x => x.Role).Include(x => x.Resident).SingleOrDefaultAsync(x => x.Id == id);
            if (account is null || account.Status != AccountStatus.Approved ||
                (account.Role.Name == AccountRoles.Resident && account.Resident?.Status != ResidentStatus.Active) ||
                (account.Role.Name != AccountRoles.Resident && !StaffPermissions.IsStaff(account.Role.Name)))
            {
                context.RejectPrincipal(); await context.HttpContext.SignOutAsync(); return;
            }
            if (context.Principal?.FindFirstValue(ClaimTypes.Role) != account.Role.Name)
            {
                context.ReplacePrincipal(new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()), new Claim(ClaimTypes.Name, account.Resident?.Name ?? account.Username),
                    new Claim(ClaimTypes.Role, account.Role.Name)
                }, CookieAuthenticationDefaults.AuthenticationScheme)));
                context.ShouldRenew = true;
            }
        };
    });

var app = builder.Build();

if (setupDatabase || createAdmin || createSuperadmin)
{
    try
    {
        await DatabaseSetup.RunAsync(app.Services, createAdmin, createSuperadmin);
    }
    catch (Exception exception) when (exception is SqlException or DbUpdateException or InvalidOperationException)
    {
        Console.Error.WriteLine($"Setup database gagal. {exception.Message}");
        Environment.ExitCode = 1;
    }

    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
