using System.ComponentModel.DataAnnotations;

namespace SiWarga.Models;

public sealed class ProfileForm
{
    [Required(ErrorMessage = "Masukkan nama tampilan."), StringLength(100)] public string DisplayName { get; set; } = "";
    [Required, CustomValidation(typeof(AccountInputRules), nameof(AccountInputRules.ValidateEmail))] public string Email { get; set; } = "";
    [RegularExpression("[+]?[0-9]{8,14}", ErrorMessage = "Nomor telepon harus 8–14 angka, boleh diawali +.")]
    public string? Phone { get; set; }
    public IFormFile? Photo { get; set; }
    public bool RemovePhoto { get; set; }
    [DataType(DataType.Password), StringLength(128)] public string? CurrentPassword { get; set; }
    public string? OriginalVersion { get; set; } = "";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string Username { get; set; } = "";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string Role { get; set; } = "";
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public bool HasPhoto { get; set; }
}
