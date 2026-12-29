namespace SiWarga.Data;

public sealed class GalleryPhoto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string PhotoPath { get; set; } = "";
    public DateTime TakenOn { get; set; }
}

public sealed class MapLocation
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string? Description { get; set; }
}
