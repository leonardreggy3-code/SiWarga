using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

internal static class ExperienceMapping
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(item =>
        {
            item.ToTable("user_profiles"); item.HasKey(x => x.UserId);
            item.Property(x => x.UserId).HasColumnName("id_user").ValueGeneratedNever();
            item.Property(x => x.DisplayName).HasColumnName("display_name").HasColumnType("nvarchar(100)");
            item.Property(x => x.Phone).HasColumnName("phone").HasColumnType("varchar(15)");
            item.Property(x => x.PhotoPath).HasColumnName("photo_path").HasColumnType("varchar(36)");
            item.Property(x => x.Version).HasColumnName("version").IsRowVersion();
            item.HasOne(x => x.User).WithOne().HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AppNotification>(item =>
        {
            item.ToTable("app_notifications", table =>
            {
                table.HasCheckConstraint("CK_app_notifications_audience", "[audience] IN ('resident','staff')");
                table.HasCheckConstraint("CK_app_notifications_recipient", "[audience] = 'resident' OR [id_warga] IS NULL");
            });
            item.Property(x => x.Id).HasColumnName("id_notification");
            item.Property(x => x.Audience).HasColumnName("audience").HasColumnType("varchar(12)");
            item.Property(x => x.Module).HasColumnName("module").HasColumnType("varchar(30)");
            item.Property(x => x.ResidentId).HasColumnName("id_warga");
            item.Property(x => x.Title).HasColumnName("title").HasColumnType("nvarchar(150)");
            item.Property(x => x.Message).HasColumnName("message").HasColumnType("nvarchar(500)");
            item.Property(x => x.Url).HasColumnName("url").HasColumnType("varchar(256)");
            item.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2");
            item.HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
            item.HasIndex(x => new { x.Audience, x.ResidentId, x.Id });
        });
        modelBuilder.Entity<NotificationRead>(item =>
        {
            item.ToTable("notification_reads"); item.HasKey(x => new { x.UserId, x.NotificationId });
            item.Property(x => x.UserId).HasColumnName("id_user");
            item.Property(x => x.NotificationId).HasColumnName("id_notification");
            item.Property(x => x.ReadAt).HasColumnName("read_at").HasColumnType("datetime2");
            item.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            item.HasOne(x => x.Notification).WithMany().HasForeignKey(x => x.NotificationId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
