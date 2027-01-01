using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Controllers;

public partial class WargaController
{
    [HttpGet]
    public async Task<IActionResult> RingkasanKas(string? bulan, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var start = DateTime.TryParseExact(bulan, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? new DateOnly(parsed.Year, parsed.Month, 1) : new DateOnly(today.Year, today.Month, 1);
        var end = start.AddDays(DateTime.DaysInMonth(start.Year, start.Month) - 1);
        var previous = await db.CashTransactions.AsNoTracking().Where(x => x.Date < start)
            .SumAsync(x => (decimal?)(x.Kind == CashKind.Income ? x.Amount : -x.Amount), cancellationToken) ?? 0m;
        var transactions = await db.CashTransactions.AsNoTracking().Where(x => x.Date >= start && x.Date <= end)
            .OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
        var income = transactions.Where(x => x.Kind == CashKind.Income).Sum(x => x.Amount);
        var expense = transactions.Where(x => x.Kind == CashKind.Expense).Sum(x => x.Amount);
        return View(new ResidentCashSummaryViewModel(start.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            transactions.Count > 0 ? "Terverifikasi Pengurus RT" : "Belum ada transaksi periode ini",
            previous, income, expense, previous + income - expense,
            transactions.Select(x => new ResidentCashTransaction(x.Date,
                string.IsNullOrWhiteSpace(x.Description) ? x.Category : x.Category + " - " + x.Description,
                CashKind.Label(x.Kind), x.Kind, x.Amount)).ToList()));
    }
}
