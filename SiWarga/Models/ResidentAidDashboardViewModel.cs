using SiWarga.Data;

namespace SiWarga.Models;

public sealed record ResidentAidDashboardViewModel(
    string SelectedMonth,
    IReadOnlyList<SocialAid> Programs,
    int Residents,
    int Seniors);
