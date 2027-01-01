using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SiWarga.Data;

namespace SiWarga.Models;

public sealed class GalleryForm
{
    [Range(0, int.MaxValue)] public int Id { get; set; }
    [Required(ErrorMessage = "Masukkan judul foto."), StringLength(100)]
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    [Required(ErrorMessage = "Pilih tanggal kegiatan.")]
    public DateOnly? TakenOn { get; set; }
    public IFormFile? Photo { get; set; }
    [BindNever] public bool HasPhoto { get; set; }
}

public sealed class MapLocationForm
{
    [Range(0, int.MaxValue)] public int Id { get; set; }
    [Required(ErrorMessage = "Masukkan nama lokasi."), StringLength(100)]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "Masukkan kategori lokasi."), StringLength(50)]
    public string Category { get; set; } = "";
    public string? Description { get; set; }
}

public sealed record MapGalleryViewModel(IReadOnlyList<MapLocation> Locations, IReadOnlyList<GalleryPhoto> Photos);
public sealed record DeleteContentForm(int Id, string Title, string DeleteAction, string BackAction);
