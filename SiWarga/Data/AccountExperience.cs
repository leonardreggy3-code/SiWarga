namespace SiWarga.Data;

public sealed class UserProfile
{
    public int UserId { get; set; }
    public UserAccount User { get; set; } = null!;
    public string DisplayName { get; set; } = "";
    public string? Phone { get; set; }
    public string? PhotoPath { get; set; }
    public byte[] Version { get; set; } = [];
}

public sealed class AppNotification
{
    public long Id { get; set; }
    public string Audience { get; set; } = "resident";
    public string Module { get; set; } = "";
    public int? ResidentId { get; set; }
    public Resident? Resident { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class NotificationRead
{
    public int UserId { get; set; }
    public UserAccount User { get; set; } = null!;
    public long NotificationId { get; set; }
    public AppNotification Notification { get; set; } = null!;
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
}

public static class Notice
{
    public static AppNotification Staff(string module, string title, string message, string url) =>
        new() { Audience = "staff", Module = module, Title = title, Message = message, Url = url };
    public static AppNotification Resident(string module, string title, string message, string url, int? residentId = null) =>
        new() { Audience = "resident", Module = module, Title = title, Message = message, Url = url, ResidentId = residentId };
}
