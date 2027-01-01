namespace SiWarga.Models;

public sealed record AdminAppointment(
    int Id,
    string ResidentName,
    DateOnly Date,
    TimeOnly Time,
    string Location,
    string Purpose,
    string Status,
    string Note = "");

public sealed record AdminPublication(
    string Title,
    string Category,
    DateOnly Date,
    string Description,
    bool Published);

public sealed record AdminPublicationsViewModel(bool IsGallery, IReadOnlyList<AdminPublication> Items);
