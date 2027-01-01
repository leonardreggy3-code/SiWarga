using System.ComponentModel.DataAnnotations;

namespace SiWarga.Models;

public sealed class ChatSendForm
{
    public int? ConversationId { get; set; }
    [Required(ErrorMessage = "Tuliskan pesan Anda.")]
    [StringLength(2000, ErrorMessage = "Pesan maksimal 2.000 karakter.")]
    public string Body { get; set; } = "";
    public Guid ClientMessageId { get; set; }
}
public sealed record ChatMessageItem(long Id, string Body, DateTime SentAt, bool Mine, string Sender);
public sealed record ChatThreadItem(int Id, string Name, string Username, DateTime UpdatedAt, int Unread);
public sealed record ChatFeed(int? ConversationId, IReadOnlyList<ChatMessageItem> Messages, bool HasOlder);
public sealed record SapaChatPage(bool IsChairman, ChatFeed Feed, IReadOnlyList<ChatThreadItem> Threads, string Name, string? Search);
