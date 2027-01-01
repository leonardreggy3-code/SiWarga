using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using SiWarga.Data;

namespace SiWarga.Models;

public sealed class SocialAidForm
{
    [Range(0, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Masukkan nama program bansos.")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? DistributionDate { get; set; }
}

public sealed class SocialAidRecipientForm
{
    [Range(0, int.MaxValue)]
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Pilih program bansos.")]
    public int AidId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Pilih warga penerima.")]
    public int ResidentId { get; set; }

    [Required]
    [RegularExpression("pending|received|cancelled", ErrorMessage = "Status penerima tidak valid.")]
    public string Status { get; set; } = "pending";

    public List<SelectListItem> Programs { get; set; } = [];
    public List<SelectListItem> Residents { get; set; } = [];
}

public sealed record SocialAidAdminViewModel(
    IReadOnlyList<SocialAid> Programs, IReadOnlyList<SocialAidRecipient> Recipients);
