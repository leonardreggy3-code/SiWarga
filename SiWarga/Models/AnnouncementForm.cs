using System.ComponentModel.DataAnnotations;

namespace SiWarga.Models;

public sealed record AnnouncementPreview(string Title, DateTime PublishedOn);

public sealed class AnnouncementForm
{
    [Range(0, int.MaxValue)]
    public int Id { get; set; }

    [Required(ErrorMessage = "Masukkan judul pengumuman.")]
    [StringLength(150, ErrorMessage = "Judul pengumuman maksimal 150 karakter.")]
    [Display(Name = "Judul")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Masukkan isi pengumuman.")]
    [Display(Name = "Isi pengumuman")]
    public string Body { get; set; } = "";

    [Required(ErrorMessage = "Pilih tanggal pengumuman.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tanggal pengumuman")]
    public DateOnly? PublishedOn { get; set; }
}
