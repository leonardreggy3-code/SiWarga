namespace SiWarga.Data;

public sealed class SocialAid
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public DateOnly? DistributionDate { get; set; }
}

public sealed class SocialAidRecipient
{
    public int Id { get; set; }
    public int ResidentId { get; set; }
    public Resident Resident { get; set; } = null!;
    public int AidId { get; set; }
    public SocialAid Aid { get; set; } = null!;
    public string Status { get; set; } = "pending";
}
