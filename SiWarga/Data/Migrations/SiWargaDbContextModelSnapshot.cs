using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
internal sealed class SiWargaDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => BuildSapaChatModel(modelBuilder);

    internal static void BuildSapaChatModel(ModelBuilder model)
    {
        BuildLetterPdfModel(model);
        model.Entity("SiWarga.Data.ChatConversation", x =>
        {
            x.ToTable("chat_conversations");
            x.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").UseIdentityColumn();
            x.Property<int>("OwnerUserId").HasColumnType("int");
            x.Property<DateTime>("UpdatedAt").HasColumnType("datetime2");
            x.HasKey("Id"); x.HasIndex("OwnerUserId").IsUnique(); x.HasIndex("UpdatedAt", "Id");
            x.HasOne("SiWarga.Data.UserAccount", "Owner").WithMany().HasForeignKey("OwnerUserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        model.Entity("SiWarga.Data.ChatMessage", x =>
        {
            x.ToTable("chat_messages", t => t.HasCheckConstraint("CK_chat_messages_body", "LEN(LTRIM(RTRIM([Body]))) BETWEEN 1 AND 2000"));
            x.Property<long>("Id").ValueGeneratedOnAdd().HasColumnType("bigint").UseIdentityColumn();
            x.Property<int>("ConversationId").HasColumnType("int");
            x.Property<int>("SenderUserId").HasColumnType("int");
            x.Property<Guid>("ClientMessageId").HasColumnType("uniqueidentifier");
            x.Property<string>("Body").IsRequired().HasColumnType("nvarchar(2000)");
            x.Property<DateTime>("SentAt").HasColumnType("datetime2");
            x.Property<long>("NotificationId").HasColumnType("bigint");
            x.HasKey("Id"); x.HasIndex("ConversationId", "Id"); x.HasIndex("SenderUserId", "ClientMessageId").IsUnique(); x.HasIndex("NotificationId").IsUnique();
            x.HasOne("SiWarga.Data.ChatConversation", "Conversation").WithMany().HasForeignKey("ConversationId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            x.HasOne("SiWarga.Data.UserAccount", "Sender").WithMany().HasForeignKey("SenderUserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            x.HasOne("SiWarga.Data.AppNotification", "Notification").WithMany().HasForeignKey("NotificationId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        model.Entity("SiWarga.Data.ChatRead", x =>
        {
            x.ToTable("chat_reads");
            x.Property<int>("ConversationId").HasColumnType("int");
            x.Property<int>("UserId").HasColumnType("int");
            x.Property<long>("LastMessageId").HasColumnType("bigint");
            x.HasKey("ConversationId", "UserId"); x.HasIndex("UserId");
            x.HasOne("SiWarga.Data.ChatConversation", "Conversation").WithMany().HasForeignKey("ConversationId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            x.HasOne("SiWarga.Data.UserAccount", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildLetterPdfModel(ModelBuilder modelBuilder)
    {
        BuildExperienceModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.LetterIssue", issue =>
        {
            issue.ToTable("letter_issues");
            issue.Property<int>("RequestId").HasColumnName("id_permohonan").HasColumnType("int");
            issue.Property<DateTime>("IssuedAt").HasColumnName("issued_at").HasColumnType("datetime2");
            issue.Property<byte[]>("Pdf").IsRequired().HasColumnName("pdf").HasColumnType("varbinary(max)");
            issue.HasKey("RequestId");
            issue.HasOne("SiWarga.Data.LetterRequest", "Request").WithOne().HasForeignKey("SiWarga.Data.LetterIssue", "RequestId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildExperienceModel(ModelBuilder modelBuilder)
    {
        BuildInventoryModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.AccountRole").HasData(new { Id = 5, Name = "Pengurus Inventaris" }, new { Id = 6, Name = "Sekretaris" });
        modelBuilder.Entity("SiWarga.Data.UserProfile", item =>
        {
            item.ToTable("user_profiles");
            item.Property<int>("UserId").HasColumnName("id_user").HasColumnType("int");
            item.Property<string>("DisplayName").IsRequired().HasColumnName("display_name").HasColumnType("nvarchar(100)");
            item.Property<string>("Phone").HasColumnName("phone").HasColumnType("varchar(15)");
            item.Property<string>("PhotoPath").HasColumnName("photo_path").HasColumnType("varchar(36)");
            item.Property<byte[]>("Version").IsRequired().IsConcurrencyToken().ValueGeneratedOnAddOrUpdate().HasColumnName("version").HasColumnType("rowversion");
            item.HasKey("UserId");
            item.HasOne("SiWarga.Data.UserAccount", "User").WithOne().HasForeignKey("SiWarga.Data.UserProfile", "UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("SiWarga.Data.AppNotification", item =>
        {
            item.ToTable("app_notifications", table =>
            {
                table.HasCheckConstraint("CK_app_notifications_audience", "[audience] IN ('resident','staff')");
                table.HasCheckConstraint("CK_app_notifications_recipient", "[audience] = 'resident' OR [id_warga] IS NULL");
            });
            item.Property<long>("Id").ValueGeneratedOnAdd().HasColumnName("id_notification").HasColumnType("bigint").UseIdentityColumn();
            item.Property<string>("Audience").IsRequired().HasColumnName("audience").HasColumnType("varchar(12)");
            item.Property<string>("Module").IsRequired().HasColumnName("module").HasColumnType("varchar(30)");
            item.Property<int?>("ResidentId").HasColumnName("id_warga").HasColumnType("int");
            item.Property<string>("Title").IsRequired().HasColumnName("title").HasColumnType("nvarchar(150)");
            item.Property<string>("Message").IsRequired().HasColumnName("message").HasColumnType("nvarchar(500)");
            item.Property<string>("Url").IsRequired().HasColumnName("url").HasColumnType("varchar(256)");
            item.Property<DateTime>("CreatedAt").HasColumnName("created_at").HasColumnType("datetime2");
            item.HasKey("Id"); item.HasIndex("Audience", "ResidentId", "Id"); item.HasIndex("ResidentId");
            item.HasOne("SiWarga.Data.Resident", "Resident").WithMany().HasForeignKey("ResidentId").OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity("SiWarga.Data.NotificationRead", item =>
        {
            item.ToTable("notification_reads");
            item.Property<int>("UserId").HasColumnName("id_user").HasColumnType("int");
            item.Property<long>("NotificationId").HasColumnName("id_notification").HasColumnType("bigint");
            item.Property<DateTime>("ReadAt").HasColumnName("read_at").HasColumnType("datetime2");
            item.HasKey("UserId", "NotificationId"); item.HasIndex("NotificationId");
            item.HasOne("SiWarga.Data.UserAccount", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            item.HasOne("SiWarga.Data.AppNotification", "Notification").WithMany().HasForeignKey("NotificationId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildInventoryModel(ModelBuilder modelBuilder)
    {
        BuildLetterModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.InventoryItem", item =>
        {
            item.ToTable("inventaris", table =>
            {
                table.HasCheckConstraint("CK_inventaris_jumlah", "[jumlah] >= 0");
                table.HasCheckConstraint("CK_inventaris_status", "[status] IN ('available', 'unavailable')");
            });
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_barang").UseIdentityColumn();
            item.Property<string>("Name").IsRequired().HasColumnType("varchar(100)").HasColumnName("nama_barang");
            item.Property<int>("Quantity").HasColumnType("int").HasColumnName("jumlah");
            item.Property<string>("Status").IsRequired().HasColumnType("varchar(50)").HasColumnName("status");
            item.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("keterangan");
            item.HasKey("Id");
        });
        modelBuilder.Entity("SiWarga.Data.InventoryLoan", loan =>
        {
            loan.ToTable("peminjaman_inventaris", table =>
            {
                table.HasCheckConstraint("CK_peminjaman_jumlah", "[jumlah_pinjam] > 0");
                table.HasCheckConstraint("CK_peminjaman_status", "[status] IN ('pending', 'active', 'return_pending', 'returned', 'rejected', 'cancelled')");
                table.HasCheckConstraint("CK_peminjaman_kembali", "([status] = 'returned' AND [tanggal_kembali] IS NOT NULL AND [tanggal_kembali] >= [tanggal_pinjam]) OR ([status] <> 'returned' AND [tanggal_kembali] IS NULL)");
            });
            loan.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_peminjaman").UseIdentityColumn();
            loan.Property<int>("ItemId").HasColumnType("int").HasColumnName("id_barang");
            loan.Property<int>("ResidentId").HasColumnType("int").HasColumnName("id_warga");
            loan.Property<int>("Quantity").HasColumnType("int").HasColumnName("jumlah_pinjam");
            loan.Property<DateOnly>("BorrowDate").HasColumnType("date").HasColumnName("tanggal_pinjam");
            loan.Property<DateOnly?>("ReturnDate").HasColumnType("date").HasColumnName("tanggal_kembali");
            loan.Property<string>("Status").IsRequired().HasColumnType("varchar(30)").HasColumnName("status");
            loan.HasKey("Id"); loan.HasIndex("ItemId", "Status"); loan.HasIndex("ResidentId");
        });
        modelBuilder.Entity("SiWarga.Data.InventoryLoan", loan =>
        {
            loan.HasOne("SiWarga.Data.InventoryItem", "Item").WithMany().HasForeignKey("ItemId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            loan.HasOne("SiWarga.Data.Resident", "Resident").WithMany().HasForeignKey("ResidentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildLetterModel(ModelBuilder modelBuilder)
    {
        BuildCashModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.LetterType", item =>
        {
            item.ToTable("jenis_surat");
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_jenis_surat").UseIdentityColumn();
            item.Property<string>("Name").IsRequired().HasColumnType("varchar(100)").HasColumnName("nama_surat");
            item.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("deskripsi");
            item.HasKey("Id"); item.HasIndex("Name").IsUnique();
            item.HasData(new { Id = 1, Name = "Surat Keterangan Domisili", Description = "Administrasi tempat tinggal." },
                new { Id = 2, Name = "Surat Keterangan Usaha", Description = "Usaha pribadi atau UMKM." },
                new { Id = 3, Name = "Surat Pengantar Nikah", Description = "Pendaftaran pernikahan." },
                new { Id = 4, Name = "Surat Keterangan Tidak Mampu", Description = "Bantuan sosial atau pendidikan." },
                new { Id = 5, Name = "Surat Keterangan Kelahiran", Description = "Administrasi kelahiran." },
                new { Id = 6, Name = "Surat Keterangan Kematian", Description = "Administrasi kematian." });
        });
        modelBuilder.Entity("SiWarga.Data.LetterRequest", item =>
        {
            item.ToTable("permohonan_surat", table => table.HasCheckConstraint("CK_permohonan_surat_status", "[status] IN ('pending', 'processing', 'approved', 'rejected')"));
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_permohonan").UseIdentityColumn();
            item.Property<int>("ResidentId").HasColumnType("int").HasColumnName("id_warga");
            item.Property<int>("LetterTypeId").HasColumnType("int").HasColumnName("id_jenis_surat");
            item.Property<string>("Purpose").IsRequired().HasColumnType("varchar(max)").HasColumnName("keperluan");
            item.Property<string>("LetterNumber").HasColumnType("varchar(50)").HasColumnName("nomor_surat");
            item.Property<DateTime>("SubmittedAt").HasColumnType("datetime").HasColumnName("tanggal_pengajuan");
            item.Property<string>("Status").IsRequired().HasColumnType("varchar(256)").HasColumnName("status");
            item.HasKey("Id"); item.HasIndex("ResidentId"); item.HasIndex("LetterTypeId");
            item.HasIndex("LetterNumber").IsUnique().HasFilter("[nomor_surat] IS NOT NULL");
            item.HasOne("SiWarga.Data.Resident", "Resident").WithMany().HasForeignKey("ResidentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            item.HasOne("SiWarga.Data.LetterType", "LetterType").WithMany().HasForeignKey("LetterTypeId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
        modelBuilder.Entity("SiWarga.Data.LetterDocument", item =>
        {
            item.ToTable("dokumen_surat");
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_dokumen").UseIdentityColumn();
            item.Property<int>("RequestId").HasColumnType("int").HasColumnName("id_permohonan");
            item.Property<string>("FileName").IsRequired().HasColumnType("varchar(150)").HasColumnName("nama_file");
            item.Property<string>("FilePath").IsRequired().HasColumnType("varchar(255)").HasColumnName("path_file");
            item.Property<DateTime>("UploadedAt").HasColumnType("datetime").HasColumnName("tanggal_upload");
            item.HasKey("Id"); item.HasIndex("RequestId");
            item.HasOne("SiWarga.Data.LetterRequest", "Request").WithMany("Documents").HasForeignKey("RequestId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildCashModel(ModelBuilder modelBuilder)
    {
        BuildAppointmentsModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.CashTransaction", item =>
        {
            item.ToTable("kas_transaksi", table =>
            {
                table.HasCheckConstraint("CK_kas_transaksi_jenis", "[jenis] IN ('income', 'expense')");
                table.HasCheckConstraint("CK_kas_transaksi_nominal", "[nominal] > 0");
            });
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_transaksi").UseIdentityColumn();
            item.Property<int?>("UserId").HasColumnType("int").HasColumnName("id_user");
            item.Property<string>("Kind").IsRequired().HasColumnType("varchar(20)").HasColumnName("jenis");
            item.Property<string>("Category").IsRequired().HasColumnType("varchar(100)").HasColumnName("kategori");
            item.Property<decimal>("Amount").HasColumnType("decimal(12,2)").HasColumnName("nominal");
            item.Property<DateOnly>("Date").HasColumnType("date").HasColumnName("tanggal");
            item.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("keterangan");
            item.Property<string>("ReceiptPath").HasColumnType("varchar(256)").HasColumnName("bukti_transaksi");
            item.HasKey("Id");
            item.HasIndex("Date");
            item.HasIndex("UserId");
            item.HasOne("SiWarga.Data.UserAccount", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void BuildAppointmentsModel(ModelBuilder modelBuilder)
    {
        BuildGalleryLocationModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.Appointment", item =>
        {
            item.ToTable("janji_temu");
            item.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_janji").UseIdentityColumn();
            item.Property<int>("UserId").HasColumnType("int").HasColumnName("id_user");
            item.Property<string>("Purpose").IsRequired().HasColumnType("varchar(max)").HasColumnName("keperluan");
            item.Property<DateOnly>("Date").HasColumnType("date").HasColumnName("tanggal");
            item.Property<TimeOnly>("Time").HasColumnType("time").HasColumnName("waktu");
            item.Property<string>("Status").IsRequired().HasColumnType("varchar(30)").HasColumnName("status");
            item.HasKey("Id");
            item.HasIndex("Date", "Time").IsUnique().HasFilter("[status] = 'approved'");
            item.HasIndex("UserId", "Date", "Time").IsUnique().HasFilter("[status] IN ('pending', 'approved')");
            item.HasOne("SiWarga.Data.UserAccount", "User").WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildGalleryLocationModel(ModelBuilder modelBuilder)
    {
        BuildSocialAidModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.GalleryPhoto", photo =>
        {
            photo.ToTable("galeri");
            photo.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_galeri").UseIdentityColumn();
            photo.Property<string>("Title").IsRequired().HasColumnType("varchar(100)").HasColumnName("judul");
            photo.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("deskripsi");
            photo.Property<string>("PhotoPath").IsRequired().HasColumnType("varchar(255)").HasColumnName("path_foto");
            photo.Property<DateTime>("TakenOn").HasColumnType("datetime").HasColumnName("tanggal_galeri");
            photo.HasKey("Id");
        });
        modelBuilder.Entity("SiWarga.Data.MapLocation", location =>
        {
            location.ToTable("denah_lokasi");
            location.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_lokasi").UseIdentityColumn();
            location.Property<string>("Name").IsRequired().HasColumnType("varchar(100)").HasColumnName("nama_lokasi");
            location.Property<string>("Category").IsRequired().HasColumnType("varchar(50)").HasColumnName("kategori");
            location.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("deskripsi");
            location.HasKey("Id");
        });
    }

    internal static void BuildSocialAidModel(ModelBuilder modelBuilder)
    {
        BuildAnnouncementsModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.SocialAid", aid =>
        {
            aid.ToTable("bansos");
            aid.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_bansos").UseIdentityColumn();
            aid.Property<string>("Name").IsRequired().HasColumnType("varchar(100)").HasColumnName("nama_bansos");
            aid.Property<string>("Description").HasColumnType("varchar(max)").HasColumnName("deskripsi");
            aid.Property<DateOnly?>("DistributionDate").HasColumnType("date").HasColumnName("tanggal_bansos");
            aid.HasKey("Id");
        });
        modelBuilder.Entity("SiWarga.Data.SocialAidRecipient", recipient =>
        {
            recipient.ToTable("penerima_bansos");
            recipient.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_penerima").UseIdentityColumn();
            recipient.Property<int>("ResidentId").HasColumnType("int").HasColumnName("id_warga");
            recipient.Property<int>("AidId").HasColumnType("int").HasColumnName("id_bansos");
            recipient.Property<string>("Status").IsRequired().HasColumnType("varchar(30)").HasColumnName("status");
            recipient.HasKey("Id");
            recipient.HasIndex("ResidentId");
            recipient.HasIndex("AidId", "ResidentId").IsUnique();
            recipient.HasOne("SiWarga.Data.SocialAid", "Aid").WithMany()
                .HasForeignKey("AidId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            recipient.HasOne("SiWarga.Data.Resident", "Resident").WithMany()
                .HasForeignKey("ResidentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
        });
    }

    internal static void BuildAnnouncementsModel(ModelBuilder modelBuilder)
    {
        BuildInitialModel(modelBuilder);
        modelBuilder.Entity("SiWarga.Data.Announcement", announcement =>
        {
            announcement.ToTable("pengumuman");
            announcement.Property<int>("Id").ValueGeneratedOnAdd()
                .HasColumnType("int").HasColumnName("id_pengumuman").UseIdentityColumn();
            announcement.Property<string>("Title").IsRequired().HasColumnType("varchar(150)").HasColumnName("judul");
            announcement.Property<string>("Body").IsRequired().HasColumnType("varchar(max)").HasColumnName("isi");
            announcement.Property<DateTime>("PublishedOn").HasColumnType("datetime").HasColumnName("tanggal_pengumuman");
            announcement.HasKey("Id");
        });
    }

    internal static void BuildInitialModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 128);
        modelBuilder.UseIdentityColumns();

        modelBuilder.Entity("SiWarga.Data.AccountRole", role =>
        {
            role.ToTable("roles");
            role.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_role").UseIdentityColumn();
            role.Property<string>("Name").IsRequired().HasColumnType("varchar(50)").HasColumnName("nama_role");
            role.HasKey("Id");
            role.HasIndex("Name").IsUnique();
            role.HasData(
                new { Id = 1, Name = "Warga" },
                new { Id = 2, Name = "Admin RT" },
                new { Id = 3, Name = "Bendahara RT" },
                new { Id = 4, Name = "Superadmin" });
        });

        modelBuilder.Entity("SiWarga.Data.Resident", resident =>
        {
            resident.ToTable("warga");
            resident.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_warga").UseIdentityColumn();
            resident.Property<string>("Nik").IsRequired().HasColumnType("varchar(16)").HasColumnName("nik");
            resident.Property<string>("Name").IsRequired().HasColumnType("varchar(100)").HasColumnName("nama");
            resident.Property<string>("Address").IsRequired().HasColumnType("varchar(max)").HasColumnName("alamat");
            resident.Property<string>("Phone").IsRequired().HasColumnType("varchar(15)").HasColumnName("no_telepon");
            resident.Property<DateOnly>("BirthDate").HasColumnType("date").HasColumnName("tanggal_lahir");
            resident.Property<string>("Status").IsRequired().HasColumnType("varchar(30)").HasColumnName("status_warga");
            resident.HasKey("Id");
            resident.HasIndex("Nik").IsUnique();
        });

        modelBuilder.Entity("SiWarga.Data.UserAccount", account =>
        {
            account.ToTable("users");
            account.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int").HasColumnName("id_user").UseIdentityColumn();
            account.Property<int>("RoleId").HasColumnType("int").HasColumnName("id_role");
            account.Property<int?>("ResidentId").HasColumnType("int").HasColumnName("id_warga");
            account.Property<string>("Username").IsRequired().HasColumnType("varchar(50)").HasColumnName("username");
            account.Property<string>("Email").IsRequired().HasColumnType("varchar(100)").HasColumnName("email");
            account.Property<string>("PasswordHash").IsRequired().HasColumnType("varchar(100)").HasColumnName("password");
            account.Property<string>("Status").IsRequired().HasColumnType("varchar(20)").HasColumnName("status");
            account.HasKey("Id");
            account.HasIndex("Username").IsUnique();
            account.HasIndex("Email").IsUnique();
            account.HasIndex("RoleId");
            account.HasIndex("ResidentId").IsUnique().HasFilter("[id_warga] IS NOT NULL AND [status] <> 'rejected'");
            account.HasOne("SiWarga.Data.AccountRole", "Role").WithMany()
                .HasForeignKey("RoleId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            account.HasOne("SiWarga.Data.Resident", "Resident").WithMany()
                .HasForeignKey("ResidentId").OnDelete(DeleteBehavior.Restrict);
        });
    }
}
