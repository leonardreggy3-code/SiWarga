using System.ComponentModel.DataAnnotations;

namespace SiWarga.Models;

public sealed class LoginForm
{
    [Required(ErrorMessage = "Masukkan username.")]
    [StringLength(50)]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Masukkan kata sandi.")]
    [StringLength(128)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required]
    [RegularExpression("warga|admin")]
    public string LoginRole { get; set; } = "warga";

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ResidentForm : IValidatableObject
{
    [Required(ErrorMessage = "Masukkan NIK.")]
    [RegularExpression("[0-9]{16}", ErrorMessage = "NIK harus terdiri dari 16 angka.")]
    public string Nik { get; set; } = "";

    [Required(ErrorMessage = "Masukkan nama lengkap.")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Masukkan alamat.")]
    [StringLength(500)]
    public string Address { get; set; } = "";

    private string phone = "";

    [Required(ErrorMessage = "Masukkan nomor telepon.")]
    [RegularExpression("[+]?[0-9]{8,14}", ErrorMessage = "Nomor telepon harus 8–14 angka; tanda + hanya boleh di awal. Contoh: 081234567890 atau +6281234567890.")]
    public string Phone
    {
        get => phone;
        set => phone = AccountInputRules.NormalizePhone(value);
    }

    [Required(ErrorMessage = "Masukkan tanggal lahir.")]
    [DataType(DataType.Date)]
    public DateOnly? BirthDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BirthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Tanggal lahir tidak boleh melebihi hari ini.", [nameof(BirthDate)]);
        }
    }
}

public sealed class RegistrationForm : ResidentForm
{
    [Required(ErrorMessage = "Masukkan username.")]
    [CustomValidation(typeof(AccountInputRules), nameof(AccountInputRules.ValidateUsername))]
    public string Username { get; set; } = "";

    [Required(ErrorMessage = "Masukkan email.")]
    [CustomValidation(typeof(AccountInputRules), nameof(AccountInputRules.ValidateEmail))]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Masukkan kata sandi.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Gunakan 8–128 karakter untuk kata sandi.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Konfirmasi kata sandi.")]
    [Compare(nameof(Password), ErrorMessage = "Konfirmasi kata sandi belum cocok.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ResidentEditorForm : ResidentForm
{
    public int Id { get; set; }

    [RegularExpression("pending|active|inactive")]
    public string Status { get; set; } = "active";
}

public sealed record AccountReviewRow(int Id, string Username, string Email, string Name, string Nik, string Address, string Phone, string Status);
