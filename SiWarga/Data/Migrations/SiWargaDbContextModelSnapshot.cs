using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace SiWarga.Data.Migrations;

[DbContext(typeof(SiWargaDbContext))]
internal sealed class SiWargaDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => BuildAppointmentsModel(modelBuilder);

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
