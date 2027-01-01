using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace SiWarga.Models;

public static partial class AccountInputRules
{
    public static string NormalizePhone(string? value) => PhoneSeparators().Replace(value ?? "", "");

    [GeneratedRegex(@"[\s()\-]")]
    private static partial Regex PhoneSeparators();

    private static readonly string[] BlockedFragments =
    [
        "kontol", "memek", "ngentot", "jancok", "bangsat", "bajingan", "anjing", "pelacur",
        "bokep", "porno", "pornhub", "perek", "titit", "pekok", "lonte", "jembut", "fuck", "bitch"
    ];

    private static readonly HashSet<string> BlockedWords = new(StringComparer.Ordinal)
    {
        "asu", "babi", "goblok", "tolol", "sange", "sex", "seks", "xxx", "dick", "penis", "vagina"
    };

    private static readonly Dictionary<string, string> EmailDomainTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmail.co"] = "gmail.com",
        ["gmail.cm"] = "gmail.com",
        ["gmail.con"] = "gmail.com",
        ["gmail.cmo"] = "gmail.com",
        ["gmial.com"] = "gmail.com",
        ["gmal.com"] = "gmail.com",
        ["yahoo.con"] = "yahoo.com",
        ["outlook.con"] = "outlook.com",
        ["hotmail.con"] = "hotmail.com"
    };

    public static ValidationResult? ValidateUsername(string? value) =>
        string.IsNullOrWhiteSpace(value) ? ValidationResult.Success : ToValidationResult(UsernameError(value));

    public static ValidationResult? ValidateEmail(string? value) =>
        string.IsNullOrWhiteSpace(value) ? ValidationResult.Success : ToValidationResult(EmailError(value));

    public static string? UsernameError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Masukkan username.";
        }

        if (!UsernamePattern().IsMatch(value))
        {
            return "Username harus 3–50 karakter. Gunakan huruf, angka, titik, garis bawah, atau tanda hubung.";
        }

        var lowercase = value.ToLowerInvariant();
        var compact = UsernameSeparators().Replace(lowercase, "");
        var normalized = NormalizeDigits(TrailingDigits().Replace(compact, ""));
        if (BlockedFragments.Any(word => compact.Contains(word, StringComparison.Ordinal) ||
                normalized.Contains(word, StringComparison.Ordinal)) ||
            BlockedWords.Contains(normalized) ||
            UsernameParts().Split(lowercase).Any(part => BlockedWords.Contains(part)))
        {
            return "Username mengandung kata yang tidak diizinkan. Pilih username lain.";
        }

        return null;
    }

    public static string? EmailError(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Masukkan email.";
        }

        if (value.Length > 100 || value.Any(char.IsWhiteSpace) ||
            !MailAddress.TryCreate(value, out var email) || email.Address != value ||
            !MailDomainPattern().IsMatch(email.Host) ||
            email.User.StartsWith('.') || email.User.EndsWith('.') || email.User.Contains("..", StringComparison.Ordinal))
        {
            return "Masukkan alamat email yang valid, misalnya nama@contoh.com.";
        }

        return EmailDomainTypos.TryGetValue(email.Host, out var suggestion)
            ? $"Domain email kemungkinan salah. Maksudmu {suggestion}?"
            : null;
    }

    private static ValidationResult? ToValidationResult(string? message) =>
        message is null ? ValidationResult.Success : new ValidationResult(message);

    private static string NormalizeDigits(string value) =>
        value.Replace('0', 'o').Replace('1', 'i').Replace('3', 'e')
            .Replace('4', 'a').Replace('5', 's').Replace('7', 't');

    [GeneratedRegex(@"\A[a-zA-Z0-9_.-]{3,50}\z")]
    private static partial Regex UsernamePattern();

    [GeneratedRegex(@"[_.-]")]
    private static partial Regex UsernameSeparators();

    [GeneratedRegex(@"[0-9]+\z")]
    private static partial Regex TrailingDigits();

    [GeneratedRegex(@"[^a-z]+")]
    private static partial Regex UsernameParts();

    [GeneratedRegex(@"\A(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+(?:[a-zA-Z]{2,63}|xn--[a-zA-Z0-9-]{2,59})\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MailDomainPattern();
}
