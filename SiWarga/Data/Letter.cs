namespace SiWarga.Data;
public sealed class LetterType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class LetterRequest
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public Resident Resident { get; set; } = null!;
    public int LetterTypeId { get; set; }
    public LetterType LetterType { get; set; } = null!;
    public string Purpose { get; set; } = "";
    public string? LetterNumber { get; set; }
    public DateTime SubmittedAt { get; set; }
    public string Status { get; set; } = LetterStatus.Pending;
    public List<LetterDocument> Documents { get; set; } = [];
}
public sealed class LetterDocument
{
    public int Id { get; set; }
    public int RequestId { get; set; }
    public LetterRequest Request { get; set; } = null!;
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public DateTime UploadedAt { get; set; }
}
public static class LetterStatus
{
    public const string Pending = "pending";
    public const string Processing = "processing";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public static bool IsOpen(string status) => status is Pending or Processing;
    public static string Label(string status) => status switch
    {
        Pending => "Menunggu Pemeriksaan", Processing => "Diproses",
        Approved => "Disetujui", Rejected => "Ditolak", _ => status
    };
}
