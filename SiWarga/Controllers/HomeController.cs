using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public class HomeController(SiWargaDbContext db, ILogger<HomeController> logger) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            return View(new PublicHomeViewModel(await db.LatestAnnouncements().Take(3)
                .Select(item => new AnnouncementPreview(item.Title, item.PublishedOn)).ToListAsync(cancellationToken),
                await db.GalleryPhotos.AsNoTracking().OrderByDescending(x => x.TakenOn).ThenByDescending(x => x.Id).Take(4).ToListAsync(cancellationToken)));
        }
        catch (SqlException exception)
        {
            logger.LogWarning(exception, "Database pengumuman beranda tidak dapat diakses.");
            return View(new PublicHomeViewModel([], [], false));
        }
    }

    public async Task<IActionResult> Dokumentasi(CancellationToken ct) =>
        View(await db.GalleryPhotos.AsNoTracking().OrderByDescending(x => x.TakenOn).ThenByDescending(x => x.Id).ToListAsync(ct));

    public IActionResult Denah()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
