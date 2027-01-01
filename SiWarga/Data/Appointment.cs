namespace SiWarga.Data;

public sealed class Appointment
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public UserAccount User { get; set; } = null!;
    public string Purpose { get; set; } = "";
    public DateOnly Date { get; set; }
    public TimeOnly Time { get; set; }
    public string Status { get; set; } = "pending";
}
