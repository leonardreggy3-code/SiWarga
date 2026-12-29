using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;

var setupDatabase = args.Contains("--setup-db");
var createAdmin = args.Contains("--create-admin");
args = args.Where(arg => arg is not "--setup-db" and not "--create-admin").ToArray();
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
    });

var app = builder.Build();

if (setupDatabase || createAdmin)
{
    try
    {
        await DatabaseSetup.RunAsync(app.Services, createAdmin);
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

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
