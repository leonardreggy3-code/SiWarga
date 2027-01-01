namespace SiWarga.Models;

public sealed record AdminAccountRegistration(
    int Id,
    string Name,
    string MaskedNik,
    string MaskedFamilyCard,
    string Address,
    DateOnly RegisteredOn,
    string Status,
    string Note = "");

public sealed record AdminFamily(int Id, string MaskedCardNumber, string Head, string Address);

public sealed record AdminResident(int Id, string Name, string NikEnding, int FamilyId, bool Active)
{
    public string MaskedNik => $"3175••••••••{NikEnding}";
}

public sealed record AdminPopulationViewModel(
    IReadOnlyList<AdminResident> Residents,
    IReadOnlyList<AdminFamily> Families);

public sealed record AdminLetterSubmission(
    int Id,
    DateOnly Date,
    string Applicant,
    string LetterType,
    string Status,
    IReadOnlyList<string> DocumentNames,
    string Note = "");
