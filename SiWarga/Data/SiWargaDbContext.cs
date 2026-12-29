using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

public sealed class SiWargaDbContext(DbContextOptions<SiWargaDbContext> options) : DbContext(options)
{
    public DbSet<AccountRole> Roles => Set<AccountRole>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<SocialAid> SocialAidPrograms => Set<SocialAid>();
    public DbSet<SocialAidRecipient> SocialAidRecipients => Set<SocialAidRecipient>();
    public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();
    public DbSet<MapLocation> MapLocations => Set<MapLocation>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    public IQueryable<Announcement> LatestAnnouncements() =>
        Announcements.AsNoTracking().OrderByDescending(item => item.PublishedOn).ThenByDescending(item => item.Id);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(item =>
        {
            item.ToTable("janji_temu");
            item.Property(x => x.Id).HasColumnName("id_janji");
            item.Property(x => x.UserId).HasColumnName("id_user");
            item.Property(x => x.Purpose).HasColumnName("keperluan").HasColumnType("varchar(max)");
            item.Property(x => x.Date).HasColumnName("tanggal").HasColumnType("date");
            item.Property(x => x.Time).HasColumnName("waktu").HasColumnType("time");
            item.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(30)");
            item.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            item.HasIndex(x => new { x.Date, x.Time }).IsUnique().HasFilter("[status] = 'approved'");
            item.HasIndex(x => new { x.UserId, x.Date, x.Time }).IsUnique().HasFilter("[status] IN ('pending', 'approved')");
        });
        modelBuilder.Entity<GalleryPhoto>(photo =>
        {
            photo.ToTable("galeri");
            photo.Property(x => x.Id).HasColumnName("id_galeri");
            photo.Property(x => x.Title).HasColumnName("judul").HasColumnType("varchar(100)");
            photo.Property(x => x.Description).HasColumnName("deskripsi").HasColumnType("varchar(max)");
            photo.Property(x => x.PhotoPath).HasColumnName("path_foto").HasColumnType("varchar(255)");
            photo.Property(x => x.TakenOn).HasColumnName("tanggal_galeri").HasColumnType("datetime");
        });
        modelBuilder.Entity<MapLocation>(location =>
        {
            location.ToTable("denah_lokasi");
            location.Property(x => x.Id).HasColumnName("id_lokasi");
            location.Property(x => x.Name).HasColumnName("nama_lokasi").HasColumnType("varchar(100)");
            location.Property(x => x.Category).HasColumnName("kategori").HasColumnType("varchar(50)");
            location.Property(x => x.Description).HasColumnName("deskripsi").HasColumnType("varchar(max)");
        });
        modelBuilder.Entity<SocialAid>(aid =>
        {
            aid.ToTable("bansos");
            aid.Property(x => x.Id).HasColumnName("id_bansos");
            aid.Property(x => x.Name).HasColumnName("nama_bansos").HasColumnType("varchar(100)");
            aid.Property(x => x.Description).HasColumnName("deskripsi").HasColumnType("varchar(max)");
            aid.Property(x => x.DistributionDate).HasColumnName("tanggal_bansos").HasColumnType("date");
        });
        modelBuilder.Entity<SocialAidRecipient>(recipient =>
        {
            recipient.ToTable("penerima_bansos");
            recipient.Property(x => x.Id).HasColumnName("id_penerima");
            recipient.Property(x => x.ResidentId).HasColumnName("id_warga");
            recipient.Property(x => x.AidId).HasColumnName("id_bansos");
            recipient.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(30)");
            recipient.HasIndex(x => new { x.AidId, x.ResidentId }).IsUnique();
            recipient.HasOne(x => x.Aid).WithMany().HasForeignKey(x => x.AidId).OnDelete(DeleteBehavior.Restrict);
            recipient.HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Announcement>(announcement =>
        {
            announcement.ToTable("pengumuman");
            announcement.Property(item => item.Id).HasColumnName("id_pengumuman");
            announcement.Property(item => item.Title).HasColumnName("judul").HasColumnType("varchar(150)");
            announcement.Property(item => item.Body).HasColumnName("isi").HasColumnType("varchar(max)");
            announcement.Property(item => item.PublishedOn).HasColumnName("tanggal_pengumuman").HasColumnType("datetime");
        });

        modelBuilder.Entity<AccountRole>(role =>
        {
            role.ToTable("roles");
            role.Property(x => x.Id).HasColumnName("id_role");
            role.Property(x => x.Name).HasColumnName("nama_role").HasColumnType("varchar(50)");
            role.HasIndex(x => x.Name).IsUnique();
            role.HasData(
                new AccountRole { Id = 1, Name = AccountRoles.Resident },
                new AccountRole { Id = 2, Name = AccountRoles.Admin },
                new AccountRole { Id = 3, Name = AccountRoles.Treasurer },
                new AccountRole { Id = 4, Name = AccountRoles.Superadmin });
        });

        modelBuilder.Entity<Resident>(resident =>
        {
            resident.ToTable("warga");
            resident.Property(x => x.Id).HasColumnName("id_warga");
            resident.Property(x => x.Nik).HasColumnName("nik").HasColumnType("varchar(16)");
            resident.Property(x => x.Name).HasColumnName("nama").HasColumnType("varchar(100)");
            resident.Property(x => x.Address).HasColumnName("alamat").HasColumnType("varchar(max)");
            resident.Property(x => x.Phone).HasColumnName("no_telepon").HasColumnType("varchar(15)");
            resident.Property(x => x.BirthDate).HasColumnName("tanggal_lahir").HasColumnType("date");
            resident.Property(x => x.Status).HasColumnName("status_warga").HasColumnType("varchar(30)");
            resident.HasIndex(x => x.Nik).IsUnique();
        });

        modelBuilder.Entity<UserAccount>(account =>
        {
            account.ToTable("users");
            account.Property(x => x.Id).HasColumnName("id_user");
            account.Property(x => x.RoleId).HasColumnName("id_role");
            account.Property(x => x.ResidentId).HasColumnName("id_warga");
            account.Property(x => x.Username).HasColumnName("username").HasColumnType("varchar(50)");
            account.Property(x => x.Email).HasColumnName("email").HasColumnType("varchar(100)");
            account.Property(x => x.PasswordHash).HasColumnName("password").HasColumnType("varchar(100)");
            account.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(20)");
            account.HasIndex(x => x.Username).IsUnique();
            account.HasIndex(x => x.Email).IsUnique();
            account.HasIndex(x => x.ResidentId).IsUnique()
                .HasFilter("[id_warga] IS NOT NULL AND [status] <> 'rejected'");
            account.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);
            account.HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public static bool IsDuplicate(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
