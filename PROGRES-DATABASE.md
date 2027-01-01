# Progres database SiWarga

Diperbarui pada 29 Desember 2026. Nama tabel mengikuti kamus data SDD V2 kelompok.

| No tahap | Nama tahapan | Selesai |
|---|---|---|
| 1 | Akun dan Data Warga — roles, warga, users | Selesai |
| 2 | Dashboard dan Pengumuman — pengumuman | Selesai |
| 3 | Bantuan Sosial — bansos, penerima_bansos | Selesai |
| 4 | Galeri dan Denah RT — galeri, denah_lokasi | Selesai |
| 5 | Sapa Pak RT dan Janji Temu — janji_temu | Selesai |
| 6 | Kas RT — kas_transaksi | Selesai |
| 7 | E-Surat — jenis_surat, permohonan_surat, dokumen_surat | Selesai |
| 8 | Inventaris dan Peminjaman — inventaris, peminjaman_inventaris | Selesai |
## Hasil pengujian tahap 4

- Build solusi berhasil dengan 0 error. Dua peringatan NU1902/NU1903 paket transitif System.Security.Cryptography.Pkcs 9.0.4 masih ada.
- Pemeriksaan model SQL Server dan snapshot migrasi lolos. Migrasi tahap 4 hanya menambah dua tabel sesuai SDD.
- Migrasi telah dipasang pada LocalDB SiWargaDB. Kedua tabel terlihat di SQL Server Object Explorer. Aplikasi berhasil dijalankan kembali melalui F5.
- Uji integrasi menggunakan database dan direktori media terpisah, melalui tests/Gallery-Smoke.ps1, lolos untuk tambah/edit/hapus foto dan lokasi, ganti gambar denah, pembacaan warga, penolakan foto kosong/palsu/lebih dari 5 MB, encoding teks, konfirmasi hapus, CSRF, serta pembersihan berkas foto lama.
- Uji regresi akun, pengumuman, dan bansos di skrip yang sama lolos.

| Peran | Metode uji tahap 4 | Hasil akses saat ini |
|---|---|---|
| Admin RT | Login dan permintaan HTTP ke aplikasi dengan SQL Server | Mengelola dokumentasi, gambar denah, dan lokasi |
| Warga | Login dan permintaan HTTP ke aplikasi dengan SQL Server | Membaca denah/galeri; GET dan POST pengelolaan admin ditolak |
| Belum login | Permintaan HTTP tanpa cookie | Halaman warga/admin dan foto galeri mengharuskan login |
| Bendahara RT | Evaluasi kebijakan ASP.NET di tests/SchemaCheck | Ditolak dari pengelolaan galeri/denah dan media; login/kewenangan khusus belum diterapkan |
| Superadmin | Evaluasi kebijakan ASP.NET di tests/SchemaCheck | Ditolak dari pengelolaan galeri/denah dan media; login/kewenangan khusus belum diterapkan |

Peran inventaris khusus belum dibuat. Pembagian kewenangan pengurus ditunda sesuai keputusan pengguna. Uji kebijakan role berbeda dari uji login dan alur lengkap; keduanya harus dilaporkan terpisah pada tahap berikutnya.

Integrasi tahap 4 tersedia di Admin RT → Dokumentasi/Denah RT dan Warga → Denah & Galeri. Gambar disimpan di App_Data/Media; galeri.path_foto menyimpan nama berkas. denah_lokasi berisi nama, kategori, dan deskripsi lokasi, tanpa koordinat sesuai SDD.

## Pengujian tahap 5

Build berhasil dengan dua peringatan paket transitif yang sama. Uji SQL Server pada database SiWargaJanjiUji terpisah lolos untuk pengajuan dua akun, pemisahan riwayat, penolakan pemalsuan pemilik/status, tanggal lampau, keperluan kosong, duplikat aktif, benturan waktu mulai, persetujuan, jadwal ulang, penyelesaian, penolakan, akses warga/admin/anonim, dan CSRF. Regresi tahap 1–4 juga lolos. Kebijakan ASP.NET untuk empat role diperiksa melalui SchemaCheck; login Bendahara/Superadmin tetap belum diterapkan.

Sapa Pak RT pada tahap ini adalah keperluan dengan usulan jadwal dalam janji_temu, sesuai enam kolom SDD. Percakapan/balasan teks terpisah memerlukan perincian skema lebih lanjut.

## Pengujian tahap 6

Tabel kas_transaksi sudah dipasang di SiWargaDB melalui migrasi 20261229000400_CashTransactions. Delapan kolom mengikuti SDD V2 Tabel 13; keterangan TEXT direpresentasikan sebagai varchar(max) SQL Server.

Build Release lulus 0 error (dua peringatan paket transitif NU1902/NU1903 yang sudah ada). SchemaCheck membuktikan snapshot cocok dengan migrasi dan skema akun lama tetap utuh. Uji integrasi tests/Appointment-Smoke.ps1 memakai database SQL Server LocalDB terisolasi: pemasukan, pengeluaran, saldo awal dan akhir lintas periode, validasi nominal, jenis, tanggal dan konfirmasi, bukti transaksi, encoding, pemalsuan id_user, CSRF serta regresi tahap 1–5 lulus.

| Peran | Uji tahap 6 | Hasil |
|---|---|---|
| Admin RT | Login dan HTTP | Menambah transaksi setelah verifikasi, membaca bukti transaksi |
| Warga | Login dan HTTP | Membaca ringkasan per bulan; penambahan transaksi/bukti ditolak |
| Anonim | HTTP | Login diwajibkan |
| Bendahara RT | Pemeriksaan kebijakan ASP.NET | Belum diizinkan oleh kebijakan Admin RT; login khusus ditunda |
| Superadmin | Pemeriksaan kebijakan ASP.NET | Belum diizinkan oleh kebijakan Admin RT; login khusus ditunda |

SDD tidak menyediakan kolom status verifikasi. Untuk memenuhi SRS tanpa menambah kolom, pengurus wajib memeriksa dan mengonfirmasi transaksi sebelum disimpan; transaksi yang belum dikonfirmasi tidak masuk database maupun ringkasan. Tidak ada data contoh yang dimasukkan ke database asli. Proses verifikasi terpisah antarpetugas perlu skema tambahan bila kelompok menghendakinya. Pembagian hak akses Bendahara RT dan Superadmin tetap tahap lanjutan.

## Pengujian tahap 7

Migrasi 20261229000500_Letters sudah berhasil dipasang pada SiWargaDB lokal. Tabel jenis_surat, permohonan_surat, dan dokumen_surat mengikuti SDD V2 Tabel 10–12 (ejaan id_dokumen dinormalisasi dari spasi tipografis pada SDD). Enam jenis surat dari UI awal disediakan sebagai katalog, tanpa data pengajuan atau dokumen contoh pada database asli.

Warga aktif dapat mengajukan surat menggunakan identitas dari sesi login, melihat riwayat dan detail miliknya, serta mengunduh dokumen pendukung sendiri. Admin RT dapat meninjau, memproses, menyetujui atau menolak permohonan. Nomor surat opsional ketika disetujui dan unik bila diisi. Keputusan akhir tidak dapat diubah melalui form lama, dan dokumen tidak tersedia lewat URL publik. Lampiran opsional PDF/JPG/PNG maksimal lima berkas, 5 MB per berkas; validasi signature dasar, penyimpanan di luar wwwroot, nama acak, unduh sebagai lampiran. Ini bukan pemindaian malware. Tidak ada tanda tangan elektronik atau penerbitan PDF surat otomatis; SDD tidak memiliki kolom catatan admin/riwayat timestamp keputusan, sehingga status saat ini ditampilkan tanpa mengarang riwayat.

Build Release berhasil 0 error, 2 peringatan paket lama NU1902/NU1903. SchemaCheck lulus, dan tes HTTP LocalDB terisolasi tahap 1–7 lulus termasuk alur status, pemisahan pemilik, penolakan spoof dan unggahan tidak valid, CSRF, dan nomor surat duplikat. Admin RT dan Warga diuji login dan alur nyata, anonim ditolak, Bendahara/Superadmin diuji kebijakan akses (login khusus belum dikerjakan).


## Pengujian tahap 8

Implementasi mengikuti [SDD V2 Tabel 14–15](https://drive.google.com/file/d/1K8LtKy4ix1z0ew7nviW1NCY-yGnriLxW/view) dan FR-08 pada [SRS V2](https://drive.google.com/file/d/1QkHNv9sAGAl2tznMswiQQZ91Vwe5w8i1/view). Migrasi `20261229000600_Inventory` hanya menambah dua tabel tanpa mengganti tabel sebelumnya atau menyisipkan data contoh. `keterangan` TEXT direpresentasikan sebagai varchar(max) pada SQL Server.

Admin RT dapat menambah, mengubah, menonaktifkan barang, menghapus barang tanpa riwayat, menyetujui/menolak pengajuan, serta mengonfirmasi seluruh barang telah kembali. Warga aktif dapat membaca katalog/ketersediaan, mengajukan, membatalkan pengajuan Menunggu, membaca riwayat miliknya, dan melaporkan pengembalian. Status pengembalian dari warga tidak membebaskan stok sebelum pemeriksaan admin. `tanggal_kembali` diisi tanggal pemeriksaan WIB; tidak ada batas pengembalian, satuan, atau keperluan terpisah pada skema. Pengembalian sebagian belum didukung. Persetujuan memesan stok sejak disetujui sampai kembali, sehingga tidak menggunakan perkiraan stok berdasarkan tanggal akhir.

Build Release dan SchemaCheck lulus. Uji HTTP LocalDB terisolasi tahap 1–8 lulus, termasuk dua persetujuan HTTP bersamaan terhadap stok terbatas (satu diterima, satu konflik), pemalsuan id_warga/status/tanggal kembali, pemisahan riwayat, duplikat aktif, jumlah/tanggal/barang invalid, stok tidak cukup, perubahan jumlah di bawah pinjaman aktif, perubahan stok kedaluwarsa, pengembalian berulang, tanggal mendatang, status barang tidak tersedia, pencarian, larangan hapus riwayat, dan CSRF. Penguncian baris barang di dalam transaksi SQL Server dipakai bersama oleh seluruh operasi yang mengubah atau memeriksa stok untuk mencegah pemakaian stok ganda.

| Peran | Uji tahap 8 | Hasil |
|---|---|---|
| Admin RT | Login dan HTTP SQL Server | Mengelola barang, menyetujui/menolak, memeriksa pengembalian |
| Warga aktif | Login dan HTTP SQL Server | Katalog dan riwayat sendiri; pengajuan, pembatalan Menunggu, laporan kembali |
| Anonim | HTTP | Login diwajibkan |
| Bendahara RT / Superadmin | Kebijakan ASP.NET | Tetap ditolak pada modul ini; login khusus belum diterapkan |

Pemindaian kerentanan paket pada restore awal tidak dapat menghubungi nuget.org (NU1900); build menggunakan paket yang sudah tersedia. Pengujian ini tidak menyatakan peringatan dependensi lama NU1902/NU1903 sudah diperbaiki.

Uji browser Chrome headless juga lulus: tambah barang oleh admin, registrasi dan verifikasi warga, pengajuan, persetujuan, laporan kembali, dan pemeriksaan pengembalian. Tampilan desktop 1440 px serta ponsel 390 px diperiksa; tidak ada overflow horizontal halaman atau error JavaScript. Seluruh akun/barang browser memakai database UI sementara.

Migrasi tahap 8 telah dipasang ke SiWargaDB lokal pada 29 Desember 2026. Dua tabel baru terverifikasi kosong, dan jumlah baris seluruh tabel lama tidak berubah. File yang diganti serta database dicadangkan sebelum pemasangan; folder proyek utama tetap D:\Project\SiWarga-database-tahap-1-4.


## Penyempurnaan profil, galeri publik, notifikasi, dan hak akses

Implementasi ini menambah `user_profiles`, `app_notifications`, dan `notification_reads` melalui migrasi `20261229000700_AccountExperience`, serta role Pengurus Inventaris dan Sekretaris. Tidak ada kolom atau tabel operasional SDD yang diganti. Persetujuan pengguna untuk matriks akses: Admin RT seluruh modul; Inventaris hanya inventaris; Bendahara hanya kas; Sekretaris administrasi/publikasi (akun, warga, surat, janji temu, bansos, pengumuman, galeri, denah); Superadmin halaman teknis. Seluruh akun memiliki pengaturan profil sendiri.

Teks bantuan NIK dan telepon yang diminta dihapus dari form pendaftaran; validasi dan pesan kesalahan tetap berjalan. Foto galeri di beranda publik memakai data/berkas unggahan yang sama dengan dokumentasi pengurus. Endpoint publik hanya membaca foto yang tercatat pada galeri; dokumen surat, bukti kas, dan avatar tetap terlindungi.

Pengaturan akun menyimpan nama tampilan, telepon, email, dan foto profil. Nama tampilan terpisah dari identitas warga; nomor kontak warga disinkronkan hanya ke catatan pemilik. Mengganti email membutuhkan kata sandi saat ini dan mematuhi keunikan email. Foto JPG/PNG maksimal 5 MB memakai validasi signature dasar, penyimpanan di luar wwwroot, dan pembersihan berkas lama. Versi profil mencegah formulir lama menimpa perubahan yang lebih baru. Pengecekan format bukan pemindaian malware; email baru belum dikonfirmasi lewat tautan verifikasi.

Notifikasi dibuat dalam transaksi yang sama dengan aktivitas yang berhasil disimpan, termasuk perubahan status surat/janji temu/inventaris, program dan penyaluran bansos, pengumuman, galeri, kas, serta pendaftaran warga. Status baca disimpan per akun, dan hanya ID notifikasi yang boleh dilihat akun tersebut dapat ditandai dibaca. Panel menandai ID yang sudah ditampilkan; kejadian baru yang masuk setelah snapshot itu tidak ikut hilang. Polling 30 detik hanya ketika tab aktif; status diperiksa lagi ketika tab kembali terlihat. Pemasangan awal mengangkat permohonan nyata yang masih perlu ditangani, tanpa mengarang riwayat status lampau atau data contoh.

Build Release lulus 0 error. SchemaCheck lulus untuk snapshot, migrasi tambahan, dan matriks enam role. Seluruh regresi HTTP/SQL Server tahap 1–8 serta aturan pendaftaran lulus. Uji tambahan membuktikan profil/telepon/avatar tersimpan, perubahan email terkonfirmasi kata sandi, penolakan gambar palsu dan CSRF, pemisahan avatar/notifikasi antar akun, status baca tahan reload, kejadian baru tidak tertelan status baca lama, login empat role pengurus tambahan, GET/POST modul sesuai izin, role berubah berlaku pada sesi lama, dan akun dinonaktifkan tidak dapat memakai cookie lama. Uji Chrome desktop/ponsel juga lulus untuk dropdown, profil, unggah foto, logout, titik merah, pembacaan notifikasi, tautan modul, dan foto publik; tidak ada error JavaScript atau overflow horizontal.

Pengaturan teknis saat ini menyediakan halaman panduan pemeliharaan; pengelolaan akun pengurus nyata dan perubahan konfigurasi server tidak dilakukan otomatis. Akun/peristiwa untuk pengujian dibuat hanya pada database terisolasi lalu dihapus.

## Penerbitan PDF surat otomatis

PDF A4 otomatis dibuat ketika Admin RT atau Sekretaris menyetujui pengajuan. Nomor manual tetap didukung; nomor kosong menghasilkan ID-pengajuan/RT02/bulan/tahun terbit WIB yang dilindungi indeks unik lama. Dokumen biner dan waktu terbit disimpan sekali pada tabel pendukung `letter_issues` melalui migrasi `20261230000100_LetterPdf`. Persetujuan, PDF, dan notifikasi tersimpan dalam satu transaksi; kegagalan tidak meninggalkan persetujuan tanpa PDF. Perubahan data warga/kop sesudahnya tidak mengubah PDF terbit. Tabel operasional SDD tidak diubah.

Unduhan dilayani melalui GET terautentikasi `/Warga/SuratPdf/{id}` (pemilik aktif) atau `/Pengurus/SuratPdf/{id}` (Admin RT/Sekretaris), dengan attachment dan no-store. Warga lain, anonim, Bendahara, Inventaris, dan Superadmin tidak memperoleh akses surat operasional. Pengajuan lama yang sudah disetujui tetapi belum punya PDF dapat diterbitkan melalui POST `TerbitkanPdf` oleh pengurus surat; CSRF dan penguncian baris mencegah bypass status maupun dokumen ganda. GET tidak menerbitkan/mengubah dokumen.

Template awal umum tersedia untuk enam jenis surat, memakai identitas pemohon, keperluan, tanggal terbit, kop RT 02, serta ruang tanda tangan manual. Wilayah/alamat kantor/nama Ketua RT dapat disetel pada konfigurasi Letters; tidak ada identitas wilayah/cap/tanda tangan buatan. Rincian bayi/almarhum atau peristiwa belum memiliki kolom tersendiri; format resmi tiap jenis masih perlu disesuaikan dengan kebutuhan RT. Belum ada tanda tangan elektronik.

Pembuatan akun Superadmin tersedia melalui CLI lokal `--create-superadmin`, dengan username/email unik dan password interaktif yang di-hash menggunakan implementasi yang sama dengan akun lama. Login memakai pilihan Admin dan role database Superadmin. Tidak dibuat akun bawaan, tidak mengubah role akun nyata, dan belum menambah menu CRUD akun pengurus.

Build, pemeriksaan snapshot/migrasi, regresi HTTP/SQL Server, dan renderer enam jenis/teks panjang lulus pada salinan pengujian. Uji PDF meliputi MIME/header, isolasi pemilik, status pending/rejected, akses role, isi tetap setelah biodata berubah, nomor otomatis, konflik nomor, persetujuan serentak, satu dokumen/notifikasi, penerbitan lama idempotent, CSRF, serta bootstrap/login Superadmin. PDF contoh memakai data uji, bukan data warga asli. Peringatan dependensi lama NU1902/NU1903 belum diperbaiki oleh perubahan ini.

## Pemisahan Sapa Pak RT dan Janji Temu

Sapa Pak RT kini menu chat pribadi dua arah warga–Ketua RT (role Admin RT). Janji Temu tetap khusus keperluan, usulan tanggal/waktu, dan konfirmasi jadwal. Isi pengajuan lama tidak dipindahkan ke chat dan seluruh tabel operasional sebelumnya dipertahankan. Sekretaris tetap dapat mengelola jadwal, tetapi tidak dapat membuka chat atau menerima notifikasi chat. Bendahara, pengurus inventaris, dan Superadmin juga tidak memiliki akses chat.

Migrasi tambahan `20270101000100_SapaChat` menambah `chat_conversations`, `chat_messages`, dan `chat_reads`. Setiap akun warga memiliki satu percakapan; identitas pengirim ditentukan dari sesi terverifikasi, bukan isian formulir. Pesan teks 1–2.000 karakter tersimpan bersama notifikasi dalam satu transaksi. Penguncian akun pemilik dan kunci permintaan unik mencegah percakapan/pesan ganda saat pengiriman bersamaan atau percobaan ulang. Tidak ada unggahan, penghapusan pesan, atau panggilan.

Chat menampilkan 50 pesan terakhir dan riwayat sebelumnya dapat dimuat bertahap. Pembaruan dilakukan setiap 5 detik pada tab aktif, mempertahankan fokus pengetikan dan posisi pembaca riwayat. Ketua RT dapat mencari nama/username pada daftar hingga 100 percakapan. Notifikasi pesan masuk dibatasi menurut penerima dan role. Status baca per akun hanya menandai snapshot yang sudah terlihat; pesan yang datang belakangan tetap belum dibaca. Pengiriman dan penandaan baca memakai POST dengan CSRF; batas 20 permintaan kirim per akun per menit melindungi endpoint chat. Batas waktu koneksi 12 detik membebaskan tombol kirim, mempertahankan draf dan kunci percobaan ulang. Form kirim/baca tetap tersedia tanpa JavaScript, dengan pemuatan ulang manual untuk balasan.

SchemaCheck, build, regresi SQL Server/HTTP seluruh modul sebelumnya, serta pengujian Chrome desktop dan lebar 390px lulus. Kasus chat mencakup balasan nyata dua konteks browser, riwayat tahan reload, isolasi pemilik, role/anonim, spoof pengirim, teks HTML aman, batas karakter, CSRF, pengiriman pertama bersamaan, retry bersamaan, pagination, perubahan role/akun nonaktif, batas kirim, status baca monoton dan pesan terlambat, fokus/scroll, form tanpa JavaScript, pemulihan koneksi macet, dan rekonsiliasi urutan daftar sambil mempertahankan fokus. Pemeriksaan tambahan terhadap koneksi macet terbukti gagal sebelum perbaikan dan lulus sesudahnya. Data contoh hanya dibuat pada database sementara yang dihapus setelah pengujian.

Migrasi chat sudah dipasang pada SiWargaDB lokal setelah backup database tervalidasi. Jumlah baris semua tabel lama tetap sama dan ketiga tabel chat awalnya kosong. Build Debug checkout aktif berhasil; halaman login dan proteksi rute chat diperiksa di https://localhost:7170. Peringatan paket lama NU1902/NU1903 masih ada dan tidak diubah oleh fitur chat ini.
