using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

public sealed class ChatConversation
{
    public int Id { get; set; }
    public int OwnerUserId { get; set; }
    public UserAccount Owner { get; set; } = null!;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ChatMessage
{
    public long Id { get; set; }
    public int ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;
    public int SenderUserId { get; set; }
    public UserAccount Sender { get; set; } = null!;
    public Guid ClientMessageId { get; set; }
    public string Body { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public long NotificationId { get; set; }
    public AppNotification Notification { get; set; } = null!;
}

public sealed class ChatRead
{
    public int ConversationId { get; set; }
    public ChatConversation Conversation { get; set; } = null!;
    public int UserId { get; set; }
    public UserAccount User { get; set; } = null!;
    public long LastMessageId { get; set; }
}

internal static class ChatMapping
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<ChatConversation>(x =>
        {
            x.ToTable("chat_conversations");
            x.HasIndex(c => c.OwnerUserId).IsUnique();
            x.HasIndex(c => new { c.UpdatedAt, c.Id });
            x.HasOne(c => c.Owner).WithMany().HasForeignKey(c => c.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ChatMessage>(x =>
        {
            x.ToTable("chat_messages", t => t.HasCheckConstraint("CK_chat_messages_body", "LEN(LTRIM(RTRIM([Body]))) BETWEEN 1 AND 2000"));
            x.Property(c => c.Body).HasColumnType("nvarchar(2000)");
            x.HasIndex(c => new { c.ConversationId, c.Id });
            x.HasIndex(c => new { c.SenderUserId, c.ClientMessageId }).IsUnique();
            x.HasIndex(c => c.NotificationId).IsUnique();
            x.HasOne(c => c.Conversation).WithMany().HasForeignKey(c => c.ConversationId).OnDelete(DeleteBehavior.Restrict);
            x.HasOne(c => c.Sender).WithMany().HasForeignKey(c => c.SenderUserId).OnDelete(DeleteBehavior.Restrict);
            x.HasOne(c => c.Notification).WithMany().HasForeignKey(c => c.NotificationId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ChatRead>(x =>
        {
            x.ToTable("chat_reads"); x.HasKey(c => new { c.ConversationId, c.UserId });
            x.HasOne(c => c.Conversation).WithMany().HasForeignKey(c => c.ConversationId).OnDelete(DeleteBehavior.Restrict);
            x.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
