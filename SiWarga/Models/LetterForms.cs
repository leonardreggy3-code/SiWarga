using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SiWarga.Models;

public sealed class LetterForm
{
    [Range(1, int.MaxValue, ErrorMessage = "Pilih jenis surat.")]
    public int LetterTypeId { get; set; }
    [Required(ErrorMessage = "Tuliskan keperluan surat."), StringLength(2000)]
    public string Purpose { get; set; } = "";
    public List<IFormFile> Files { get; set; } = [];
    [BindNever] public string LetterTypeName { get; set; } = "";
    [BindNever] public string ResidentName { get; set; } = "";
}
public sealed class LetterReviewForm
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Required, RegularExpression("^(pending|processing)$")] public string OriginalStatus { get; set; } = "";
    [Required, RegularExpression("^(processing|approved|rejected)$")] public string Decision { get; set; } = "";
    [StringLength(50)] public string? LetterNumber { get; set; }
}
