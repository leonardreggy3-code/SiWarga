using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SiWarga.Models;

namespace SiWarga.Data;

public static class DatabaseSetup
{
    public static async Task RunAsync(IServiceProvider services, bool createAdmin)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SiWargaDbContext>();
        await db.Database.MigrateAsync();
        Console.WriteLine("Database SiWarga dan tabel akun/warga siap.");

        if (!createAdmin)
        {
            return;
        }

        Console.Write("Username Admin RT: ");
        var username = Console.ReadLine()?.Trim().ToLowerInvariant() ?? "";
        Console.Write("Email Admin RT: ");
        var email = Console.ReadLine()?.Trim().ToLowerInvariant() ?? "";
        var validationError = AccountInputRules.UsernameError(username) ?? AccountInputRules.EmailError(email);
        if (validationError is not null)
        {
            throw new InvalidOperationException(validationError);
        }

        if (await db.Users.AnyAsync(x => x.Username == username || x.Email == email))
        {
            throw new InvalidOperationException("Username atau email sudah digunakan.");
        }

        Console.Write("Kata sandi Admin RT (12–128 karakter): ");
        var password = ReadPassword();
        if (password.Length is < 12 or > 128)
        {
            throw new InvalidOperationException("Kata sandi Admin RT harus 12–128 karakter.");
        }

        var admin = new UserAccount
        {
            Username = username,
            Email = email,
            RoleId = await db.Roles.Where(x => x.Name == AccountRoles.Admin).Select(x => x.Id).SingleAsync(),
            Status = AccountStatus.Approved
        };
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        admin.PasswordHash = hasher.HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        Console.WriteLine($"Akun Admin RT '{username}' berhasil dibuat.");
    }

    private static string ReadPassword()
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
        }

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace && password.Length > 0)
            {
                password.Length--;
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}
