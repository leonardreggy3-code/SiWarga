using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SiWarga.Data;

public sealed class SiWargaDbContext(DbContextOptions<SiWargaDbContext> options) : DbContext(options)
{
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<ChatRead> ChatReads => Set<ChatRead>();
    public DbSet<LetterIssue> LetterIssues => Set<LetterIssue>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<AppNotification> Notifications => Set<AppNotification>();
    public DbSet<NotificationRead> NotificationReads => Set<NotificationRead>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryLoan> InventoryLoans => Set<InventoryLoan>();
    public DbSet<AccountRole> Roles => Set<AccountRole>();
    public DbSet<Resident> Residents => Set<Resident>();
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<SocialAid> SocialAidPrograms => Set<SocialAid>();
    public DbSet<SocialAidRecipient> SocialAidRecipients => Set<SocialAidRecipient>();
    public DbSet<GalleryPhoto> GalleryPhotos => Set<GalleryPhoto>();
    public DbSet<MapLocation> MapLocations => Set<MapLocation>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<CashTransaction> CashTransactions => Set<CashTransaction>();
    public DbSet<LetterType> LetterTypes => Set<LetterType>();
    public DbSet<LetterRequest> LetterRequests => Set<LetterRequest>();
    public DbSet<LetterDocument> LetterDocuments => Set<LetterDocument>();

    public IQueryable<Announcement> LatestAnnouncements() =>
        Announcements.AsNoTracking().OrderByDescending(item => item.PublishedOn).ThenByDescending(item => item.Id);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        InventoryMapping.Configure(modelBuilder);
        ExperienceMapping.Configure(modelBuilder);
        LetterIssueMapping.Configure(modelBuilder);
        ChatMapping.Configure(modelBuilder);
        modelBuilder.Entity<LetterType>(item =>
        {
            item.ToTable("jenis_surat");
            item.Property(x => x.Id).HasColumnName("id_jenis_surat");
            item.Property(x => x.Name).HasColumnName("nama_surat").HasColumnType("varchar(100)");
            item.Property(x => x.Description).HasColumnName("deskripsi").HasColumnType("varchar(max)");
            item.HasIndex(x => x.Name).IsUnique();
            item.HasData(new LetterType { Id = 1, Name = "Surat Keterangan Domisili", Description = "Administrasi tempat tinggal." },
                new LetterType { Id = 2, Name = "Surat Keterangan Usaha", Description = "Usaha pribadi atau UMKM." },
                new LetterType { Id = 3, Name = "Surat Pengantar Nikah", Description = "Pendaftaran pernikahan." },
                new LetterType { Id = 4, Name = "Surat Keterangan Tidak Mampu", Description = "Bantuan sosial atau pendidikan." },
                new LetterType { Id = 5, Name = "Surat Keterangan Kelahiran", Description = "Administrasi kelahiran." },
                new LetterType { Id = 6, Name = "Surat Keterangan Kematian", Description = "Administrasi kematian." });
        });
        modelBuilder.Entity<LetterRequest>(item =>
        {
            item.ToTable("permohonan_surat", table => table.HasCheckConstraint("CK_permohonan_surat_status", "[status] IN ('pending', 'processing', 'approved', 'rejected')"));
            item.Property(x => x.Id).HasColumnName("id_permohonan");
            item.Property(x => x.ResidentId).HasColumnName("id_warga");
            item.Property(x => x.LetterTypeId).HasColumnName("id_jenis_surat");
            item.Property(x => x.Purpose).HasColumnName("keperluan").HasColumnType("varchar(max)");
            item.Property(x => x.LetterNumber).HasColumnName("nomor_surat").HasColumnType("varchar(50)");
            item.Property(x => x.SubmittedAt).HasColumnName("tanggal_pengajuan").HasColumnType("datetime");
            item.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(256)");
            item.HasOne(x => x.Resident).WithMany().HasForeignKey(x => x.ResidentId).OnDelete(DeleteBehavior.Restrict);
            item.HasOne(x => x.LetterType).WithMany().HasForeignKey(x => x.LetterTypeId).OnDelete(DeleteBehavior.Restrict);
            item.HasIndex(x => x.LetterNumber).IsUnique().HasFilter("[nomor_surat] IS NOT NULL");
        });
        modelBuilder.Entity<LetterDocument>(item =>
        {
            item.ToTable("dokumen_surat");
            item.Property(x => x.Id).HasColumnName("id_dokumen");
            item.Property(x => x.RequestId).HasColumnName("id_permohonan");
            item.Property(x => x.FileName).HasColumnName("nama_file").HasColumnType("varchar(150)");
            item.Property(x => x.FilePath).HasColumnName("path_file").HasColumnType("varchar(255)");
            item.Property(x => x.UploadedAt).HasColumnName("tanggal_upload").HasColumnType("datetime");
            item.HasOne(x => x.Request).WithMany(x => x.Documents).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<CashTransaction>(item =>
        {
            item.ToTable("kas_transaksi", table =>
            {
                table.HasCheckConstraint("CK_kas_transaksi_jenis", "[jenis] IN ('income', 'expense')");
                table.HasCheckConstraint("CK_kas_transaksi_nominal", "[nominal] > 0");
            });
            item.Property(x => x.Id).HasColumnName("id_transaksi");
            item.Property(x => x.UserId).HasColumnName("id_user");
            item.Property(x => x.Kind).HasColumnName("jenis").HasColumnType("varchar(20)");
            item.Property(x => x.Category).HasColumnName("kategori").HasColumnType("varchar(100)");
            item.Property(x => x.Amount).HasColumnName("nominal").HasColumnType("decimal(12,2)");
            item.Property(x => x.Date).HasColumnName("tanggal").HasColumnType("date");
            item.Property(x => x.Description).HasColumnName("keterangan").HasColumnType("varchar(max)");
            item.Property(x => x.ReceiptPath).HasColumnName("bukti_transaksi").HasColumnType("varchar(256)");
            item.HasIndex(x => x.Date);
            item.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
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
                new AccountRole { Id = 4, Name = AccountRoles.Superadmin },
                new AccountRole { Id = 5, Name = AccountRoles.Inventory },
                new AccountRole { Id = 6, Name = AccountRoles.Secretary });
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

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var factories = NotificationChanges.Capture(ChangeTracker);
        if (factories.Count == 0) return await base.SaveChangesAsync(cancellationToken);
        await using var transaction = Database.CurrentTransaction is null ? await Database.BeginTransactionAsync(cancellationToken) : null;
        var changed = await base.SaveChangesAsync(cancellationToken);
        Notifications.AddRange(factories.SelectMany(factory => factory()));
        await base.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return changed;
    }

    public static bool IsDuplicate(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
