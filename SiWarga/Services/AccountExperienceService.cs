using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Security;

namespace SiWarga.Services;

public sealed record AccountHeader(int UserId, string DisplayName, string Username, string Role, string Initials, string? PhotoPath, int Unread);
public sealed record NotificationItem(long Id, string Title, string Message, string Url, DateTime CreatedAt, bool Read);
public sealed record NotificationFeed(IReadOnlyList<NotificationItem> Items, int Unread, long[] VisibleIds);

public sealed class AccountExperienceService(SiWargaDbContext db)
{
    private Task<UserAccount?>? accountTask;
    public Task<UserAccount?> Account(ClaimsPrincipal principal, CancellationToken ct) => accountTask ??=
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? db.Users.AsNoTracking().Include(x => x.Role).Include(x => x.Resident)
            .SingleOrDefaultAsync(x => x.Id == id && x.Status == AccountStatus.Approved, ct)
        : Task.FromResult<UserAccount?>(null);

    public IQueryable<AppNotification> Visible(UserAccount account)
    {
        if (account.Role.Name == AccountRoles.Resident)
            return db.Notifications.AsNoTracking().Where(x => x.Audience == "resident" &&
                (x.ResidentId == null || x.ResidentId == account.ResidentId));
        var modules = StaffPermissions.Modules.Where(module => StaffPermissions.Allows(account.Role.Name, module)).ToArray();
        return db.Notifications.AsNoTracking().Where(x => x.Audience == "staff" && modules.Contains(x.Module));
    }

    public async Task<AccountHeader?> Header(ClaimsPrincipal principal, CancellationToken ct)
    {
        var account = await Account(principal, ct); if (account is null) return null;
        var profile = await db.UserProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == account.Id, ct);
        var name = profile?.DisplayName ?? account.Resident?.Name ?? account.Username;
        var initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[..1])).ToUpperInvariant();
        var unread = await Visible(account).CountAsync(x => !db.NotificationReads.Any(r => r.UserId == account.Id && r.NotificationId == x.Id), ct);
        return new(account.Id, name, account.Username, account.Role.Name, initials, profile?.PhotoPath, unread);
    }

    public async Task<NotificationFeed> Feed(UserAccount account, int limit, CancellationToken ct, long? before = null)
    {
        var query = Visible(account);
        var unread = await query.CountAsync(x => !db.NotificationReads.Any(r => r.UserId == account.Id && r.NotificationId == x.Id), ct);
        var page = before is > 0 ? query.Where(x => x.Id < before.Value) : query;
        var items = await page.OrderByDescending(x => x.Id).Take(limit).Select(x => new NotificationItem(x.Id, x.Title, x.Message, x.Url,
            DateTime.SpecifyKind(x.CreatedAt, DateTimeKind.Utc), db.NotificationReads.Any(r => r.UserId == account.Id && r.NotificationId == x.Id))).ToListAsync(ct);
        return new(items, unread, items.Select(x => x.Id).ToArray());
    }

    public async Task MarkRead(UserAccount account, long[] ids, CancellationToken ct)
    {
        var visibleIds = await Visible(account).Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct);
        foreach (var id in visibleIds.Distinct())
        {
            // Unique composite key and range lock make concurrent readers idempotent.
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [notification_reads] ([id_user],[id_notification],[read_at]) SELECT {account.Id},{id},{DateTime.UtcNow} WHERE NOT EXISTS (SELECT 1 FROM [notification_reads] WITH (UPDLOCK,HOLDLOCK) WHERE [id_user]={account.Id} AND [id_notification]={id})", ct);
        }
    }
}
