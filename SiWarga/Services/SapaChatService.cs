using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SiWarga.Data;
using SiWarga.Models;

namespace SiWarga.Services;

public sealed class ChatAccessException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed class SapaChatService(SiWargaDbContext db)
{
    public async Task<UserAccount> Actor(ClaimsPrincipal principal, CancellationToken ct)
    {
        var id = int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : 0;
        var user = await db.Users.AsNoTracking().Include(x => x.Role).Include(x => x.Resident).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null || user.Status != AccountStatus.Approved ||
            (user.Role.Name != AccountRoles.Admin && (user.Role.Name != AccountRoles.Resident || user.Resident?.Status != ResidentStatus.Active)))
            throw new ChatAccessException(403, "Akun ini tidak memiliki akses chat.");
        return user;
    }

    public async Task<ChatConversation?> Conversation(UserAccount actor, int? id, CancellationToken ct)
    {
        var query = db.ChatConversations.AsNoTracking().Include(x => x.Owner).ThenInclude(x => x.Resident);
        var conversation = id.HasValue ? await query.SingleOrDefaultAsync(x => x.Id == id, ct)
            : actor.Role.Name == AccountRoles.Resident ? await query.SingleOrDefaultAsync(x => x.OwnerUserId == actor.Id, ct) : null;
        if ((id.HasValue && conversation is null) || (conversation is not null && actor.Role.Name != AccountRoles.Admin && conversation.OwnerUserId != actor.Id))
            throw new ChatAccessException(404, "Percakapan tidak ditemukan.");
        return conversation;
    }

    public async Task<IReadOnlyList<ChatThreadItem>> Threads(UserAccount actor, string? search, CancellationToken ct)
    {
        if (actor.Role.Name != AccountRoles.Admin) throw new ChatAccessException(403, "Hanya Ketua RT yang dapat membuka daftar percakapan.");
        var query = db.ChatConversations.AsNoTracking();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search)) query = query.Where(x => x.Owner.Username.Contains(search) || (x.Owner.Resident != null && x.Owner.Resident.Name.Contains(search)));
        return await query.OrderByDescending(x => x.UpdatedAt).ThenByDescending(x => x.Id).Take(100)
            .Select(x => new ChatThreadItem(x.Id, x.Owner.Resident != null ? x.Owner.Resident.Name : x.Owner.Username,
                x.Owner.Username, DateTime.SpecifyKind(x.UpdatedAt, DateTimeKind.Utc),
                db.ChatMessages.Count(m => m.ConversationId == x.Id && m.SenderUserId == x.OwnerUserId &&
                    m.Id > (db.ChatReads.Where(r => r.ConversationId == x.Id && r.UserId == actor.Id).Select(r => (long?)r.LastMessageId).FirstOrDefault() ?? 0))))
            .ToListAsync(ct);
    }

    public async Task<ChatFeed> Feed(UserAccount actor, int? id, long? after, long? before, CancellationToken ct)
    {
        var conversation = await Conversation(actor, id, ct);
        if (conversation is null) return new(null, [], false);
        var query = db.ChatMessages.AsNoTracking().Where(x => x.ConversationId == conversation.Id);
        var page = after is > 0 ? query.Where(x => x.Id > after).OrderBy(x => x.Id).Take(50)
            : (before is > 0 ? query.Where(x => x.Id < before) : query).OrderByDescending(x => x.Id).Take(50);
        var messages = await page.Select(x => new ChatMessageItem(x.Id, x.Body, DateTime.SpecifyKind(x.SentAt, DateTimeKind.Utc),
            x.SenderUserId == actor.Id, x.SenderUserId == conversation.OwnerUserId ? "Warga" : "Ketua RT")).ToListAsync(ct);
        messages.Sort((a, b) => a.Id.CompareTo(b.Id));
        var first = messages.FirstOrDefault()?.Id;
        return new(conversation.Id, messages, first.HasValue && await query.AnyAsync(x => x.Id < first, ct));
    }

    public async Task<SapaChatPage> Page(UserAccount actor, int? id, string? search, CancellationToken ct)
    {
        var chairman = actor.Role.Name == AccountRoles.Admin;
        var threads = chairman ? await Threads(actor, search, ct) : [];
        if (chairman && id is null) id = threads.FirstOrDefault()?.Id;
        var conversation = await Conversation(actor, id, ct);
        return new(chairman, await Feed(actor, conversation?.Id, null, null, ct), threads,
            chairman ? conversation?.Owner.Resident?.Name ?? conversation?.Owner.Username ?? "Percakapan warga" : "Ketua RT", search);
    }

    public async Task<int> Send(UserAccount actor, ChatSendForm form, CancellationToken ct)
    {
        var body = form.Body?.Trim() ?? "";
        if (body.Length is < 1 or > 2000 || form.ClientMessageId == Guid.Empty)
            throw new ChatAccessException(400, "Tuliskan pesan 1–2.000 karakter lalu coba kirim kembali.");
        var existing = await Conversation(actor, form.ConversationId, ct);
        if (actor.Role.Name == AccountRoles.Admin && existing is null)
            throw new ChatAccessException(404, "Pilih percakapan warga terlebih dahulu.");
        var ownerId = existing?.OwnerUserId ?? actor.Id;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Serializes creation and sends for this resident; two first sends cannot create two threads.
        var owner = await db.Users.FromSqlInterpolated($"SELECT * FROM [users] WITH (UPDLOCK,HOLDLOCK) WHERE [id_user]={ownerId}")
            .AsNoTracking().Include(x => x.Role).Include(x => x.Resident).SingleAsync(ct);
        if (owner.Status != AccountStatus.Approved || owner.Role.Name != AccountRoles.Resident || owner.Resident?.Status != ResidentStatus.Active)
            throw new ChatAccessException(409, "Akun warga sudah tidak aktif. Pesan tidak dikirim.");
        var conversation = await db.ChatConversations.SingleOrDefaultAsync(x => x.OwnerUserId == ownerId, ct);
        var retry = await db.ChatMessages.AsNoTracking().SingleOrDefaultAsync(x => x.SenderUserId == actor.Id && x.ClientMessageId == form.ClientMessageId, ct);
        if (retry is not null)
        {
            if (retry.Body != body || retry.ConversationId != conversation?.Id)
                throw new ChatAccessException(409, "Permintaan kirim sudah digunakan. Muat ulang halaman sebelum mengirim pesan baru.");
            await transaction.CommitAsync(ct);
            return retry.ConversationId;
        }
        if (conversation is null)
        {
            conversation = new() { OwnerUserId = ownerId };
            db.ChatConversations.Add(conversation);
            await db.SaveChangesAsync(ct);
        }
        conversation.UpdatedAt = DateTime.UtcNow;
        var notification = actor.Role.Name == AccountRoles.Resident
            ? Notice.Staff("chat", "Pesan warga baru", "Ada pesan baru di Sapa Pak RT.", $"/Pengurus/SapaPakRt/{conversation.Id}")
            : Notice.Resident("chat", "Balasan Ketua RT", "Ada balasan baru di Sapa Pak RT.", "/Warga/SapaPakRt", owner.ResidentId);
        db.ChatMessages.Add(new() { ConversationId = conversation.Id, SenderUserId = actor.Id, ClientMessageId = form.ClientMessageId,
            Body = body, SentAt = conversation.UpdatedAt, Notification = notification });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return conversation.Id;
    }

    public async Task Read(UserAccount actor, int conversationId, long lastMessageId, CancellationToken ct)
    {
        var conversation = await Conversation(actor, conversationId, ct);
        if (conversation is null || !await db.ChatMessages.AnyAsync(x => x.Id == lastMessageId && x.ConversationId == conversationId, ct))
            throw new ChatAccessException(404, "Pesan tidak ditemukan.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [chat_reads] WITH (UPDLOCK,HOLDLOCK) SET [LastMessageId]=CASE WHEN [LastMessageId] < {lastMessageId} THEN {lastMessageId} ELSE [LastMessageId] END WHERE [ConversationId]={conversationId} AND [UserId]={actor.Id}; IF @@ROWCOUNT=0 INSERT INTO [chat_reads] ([ConversationId],[UserId],[LastMessageId]) VALUES ({conversationId},{actor.Id},{lastMessageId});", ct);
        var incomingResident = actor.Role.Name == AccountRoles.Admin;
        // Read only the visible snapshot. A later arrival keeps its unread bell indicator.
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [notification_reads] ([id_user],[id_notification],[read_at]) SELECT {actor.Id},m.[NotificationId],{DateTime.UtcNow} FROM [chat_messages] m WHERE m.[ConversationId]={conversationId} AND m.[Id]<={lastMessageId} AND (({incomingResident}=1 AND m.[SenderUserId]={conversation.OwnerUserId}) OR ({incomingResident}=0 AND m.[SenderUserId]<>{conversation.OwnerUserId})) AND NOT EXISTS (SELECT 1 FROM [notification_reads] r WITH (UPDLOCK,HOLDLOCK) WHERE r.[id_user]={actor.Id} AND r.[id_notification]=m.[NotificationId]);", ct);
        await transaction.CommitAsync(ct);
    }
}
