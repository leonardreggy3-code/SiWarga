using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;
using System.Globalization;

namespace SiWarga.Controllers;

[Authorize(Roles = AccountRoles.Resident)]
public partial class WargaController(SiWargaDbContext db) : Controller
{
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken) =>
        View(await db.LatestAnnouncements().Take(4).ToListAsync(cancellationToken));

    public async Task<IActionResult> Pengumuman(CancellationToken cancellationToken) =>
        View(await db.LatestAnnouncements().ToListAsync(cancellationToken));

    public async Task<IActionResult> Bansos(string? bulan, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var selectedMonth = DateTime.TryParseExact(bulan, "yyyy-MM", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsedMonth)
            ? new DateOnly(parsedMonth.Year, parsedMonth.Month, 1)
            : new DateOnly(today.Year, today.Month, 1);
        var lastDay = selectedMonth.AddDays(DateTime.DaysInMonth(selectedMonth.Year, selectedMonth.Month) - 1);
        var programs = await db.SocialAidPrograms.AsNoTracking()
            .Where(x => x.DistributionDate == null ||
                (x.DistributionDate >= selectedMonth && x.DistributionDate <= lastDay))
            .OrderBy(x => x.DistributionDate == null).ThenBy(x => x.DistributionDate).ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
        var activeResidents = db.Residents.Where(x => x.Status == ResidentStatus.Active);
        var population = await activeResidents.CountAsync(cancellationToken);
        var seniors = await activeResidents.CountAsync(x => x.BirthDate <= today.AddYears(-60), cancellationToken);
        return View(new ResidentAidDashboardViewModel(
            selectedMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture), programs, population, seniors));
    }
    public async Task<IActionResult> DenahGaleri(CancellationToken cancellationToken)
    {
        ViewData["Title"] = "Denah & Galeri";
        return View(new MapGalleryViewModel(
            await db.MapLocations.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken),
            await db.GalleryPhotos.AsNoTracking().OrderByDescending(x => x.TakenOn).ThenByDescending(x => x.Id).ToListAsync(cancellationToken)));
    }


}
