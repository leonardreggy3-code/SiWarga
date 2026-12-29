using System.ComponentModel.DataAnnotations;
using SiWarga.Data;

namespace SiWarga.Models;

public sealed class AppointmentForm
{
    [Required(ErrorMessage = "Tuliskan pertanyaan atau keperluan Anda.")]
    public string Purpose { get; set; } = "";
    [Required(ErrorMessage = "Pilih tanggal pertemuan.")]
    public DateOnly? Date { get; set; }
    [Required(ErrorMessage = "Pilih waktu pertemuan.")]
    public TimeOnly? Time { get; set; }
}

public sealed class AppointmentReviewForm
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Required] public DateOnly? Date { get; set; }
    [Required] public TimeOnly? Time { get; set; }
    [Required, RegularExpression("^(pending|approved|rejected|complete)$")]
    public string Status { get; set; } = "pending";
    [Required, RegularExpression("^(pending|approved)$")]
    public string OriginalStatus { get; set; } = "pending";
}

public sealed record ResidentAppointments(AppointmentForm Form, IReadOnlyList<Appointment> Items);

public static class AppointmentStatus
{
    public static string Label(string status) => status switch
    {
        "pending" => "Menunggu", "approved" => "Terjadwal", "rejected" => "Ditolak",
        "complete" => "Selesai", _ => status
    };
}
