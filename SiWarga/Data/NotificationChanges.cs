using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace SiWarga.Data;

internal static class NotificationChanges
{
    internal static List<Func<AppNotification[]>> Capture(ChangeTracker tracker)
    {
        var factories = new List<Func<AppNotification[]>>();
        foreach (var entry in tracker.Entries().Where(x => x.State is EntityState.Added or EntityState.Modified).ToList())
        {
            var added = entry.State == EntityState.Added;
            switch (entry.Entity)
            {
                case UserAccount account when added && account.RoleId == 1 && account.Status == AccountStatus.Pending:
                    factories.Add(() => [Notice.Staff("accounts", "Pendaftaran warga baru", "Ada akun warga yang menunggu verifikasi.", "/Pengurus/VerifikasiAkun")]); break;
                case LetterRequest letter when added:
                    factories.Add(() => [Notice.Staff("letters", "Pengajuan surat baru", "Ada permohonan surat yang perlu diperiksa.", $"/Pengurus/TinjauSurat/{letter.Id}")]); break;
                case Appointment appointment when added:
                    factories.Add(() => [Notice.Staff("appointments", "Permintaan janji temu", "Ada permintaan pertemuan yang menunggu tindak lanjut.", "/Pengurus/JanjiTemu")]); break;
                case InventoryLoan loan when added:
                    factories.Add(() => [Notice.Staff("inventory", "Pengajuan peminjaman", "Ada permohonan peminjaman inventaris baru.", "/Pengurus/Inventaris")]); break;
                case InventoryLoan loan when entry.Property(nameof(InventoryLoan.Status)).IsModified:
                    factories.Add(() => loan.Status is "return_pending" or "cancelled"
                        ? [Notice.Staff("inventory", loan.Status == "return_pending" ? "Laporan pengembalian barang" : "Peminjaman dibatalkan", "Periksa pembaruan peminjaman warga.", "/Pengurus/Inventaris")]
                        : [Notice.Resident("inventory", "Pembaruan peminjaman", $"Status peminjaman Anda: {InventoryStatus.LoanLabel(loan.Status)}.", "/Warga/Inventaris", loan.ResidentId)]); break;
                case Announcement when added:
                    factories.Add(() => [Notice.Resident("announcements", "Pengumuman baru", "Pengurus menerbitkan pengumuman untuk warga.", "/Warga/Pengumuman"),
                        Notice.Staff("announcements", "Pengumuman diterbitkan", "Ada informasi baru yang diterbitkan kepada warga.", "/Pengurus/Pengumuman")]); break;
                case GalleryPhoto when added:
                    factories.Add(() => [Notice.Resident("gallery", "Foto kegiatan baru", "Dokumentasi kegiatan telah ditambahkan.", "/Warga/DenahGaleri"),
                        Notice.Staff("gallery", "Dokumentasi kegiatan baru", "Foto kegiatan telah ditambahkan ke galeri.", "/Pengurus/Dokumentasi")]); break;
                case SocialAid aid:
                    factories.Add(() => [Notice.Resident("aid", added ? "Program bansos baru" : "Pembaruan program bansos", "Informasi program bantuan sosial telah diperbarui.", "/Warga/Bansos" + (aid.DistributionDate is { } date ? $"?bulan={date:yyyy-MM}" : "")),
                        Notice.Staff("aid", "Program bansos diperbarui", "Periksa pembaruan data program bantuan sosial.", "/Pengurus/DataBansos")]); break;
                case SocialAidRecipient recipient:
                    factories.Add(() => [Notice.Resident("aid", "Pembaruan bantuan sosial Anda", "Status bantuan sosial Anda: " + (recipient.Status switch { "received" => "Sudah diterima", "cancelled" => "Dibatalkan", _ => "Menunggu penyaluran" }) + ".", "/Warga/Bansos", recipient.ResidentId),
                        Notice.Staff("aid", "Data penerima bansos diperbarui", "Kepesertaan atau status penyaluran bantuan telah berubah.", "/Pengurus/DataBansos")]); break;
                case CashTransaction when added:
                    factories.Add(() => [Notice.Resident("cash", "Ringkasan kas diperbarui", "Ada transaksi kas RT yang telah diverifikasi.", "/Warga/RingkasanKas"),
                        Notice.Staff("cash", "Transaksi buku kas baru", "Ada transaksi kas yang telah diverifikasi dan disimpan.", "/Pengurus/BukuKas")]); break;
            }
        }
        return factories;
    }
}
