# Mencoba akun dan data penduduk SiWarga

Salinan ini memakai SQL Server LocalDB dengan instance `(localdb)\MSSQLLocalDB` dan database `SiWargaDB`. Koneksi memakai akun Windows yang menjalankan Visual Studio. Jika memakai instance lain, ubah bagian `Server=` di `SiWarga/appsettings.Development.json`.

## Siapkan database dan Admin RT

Dari folder yang berisi `SiWarga.slnx`, jalankan di terminal PowerShell:

```powershell
dotnet run --project .\SiWarga --configuration Release --launch-profile http -- --setup-db --create-admin
```

Perintah ini memasang migrasi dan meminta username, email, serta kata sandi Admin RT. Akun admin bisa langsung dipakai. Jika database sudah berisi akun Admin RT, pakai akun tersebut. Untuk menjalankan migrasi saja, hapus argumen `--create-admin`.

## Coba alur akun warga

1. Buka `SiWarga.slnx` dari folder `D:\Project\SiWarga-database-tahap-1-4` di Visual Studio dan jalankan dengan **F5**. Profil `http` memakai `http://localhost:5253`.
2. Buka **Daftar** dan isi data uji. Gunakan NIK 16 digit dan email fiktif saat mencoba.
3. Masuk dengan pilihan **Admin**, buka **Verifikasi Akun**, lalu setujui pendaftaran.
4. Keluar dari Admin dan masuk kembali dengan pilihan **Warga** serta username yang baru didaftarkan.
5. Dari akun Admin, buka **Data Penduduk** untuk melihat, mencari, menambah, atau mengubah data.

Untuk melihat penyimpanannya di Visual Studio, buka **View → SQL Server Object Explorer → Databases → SiWargaDB → Tables**. Klik kanan tabel `roles`, `warga`, atau `users` lalu pilih **View Data**. Kolom `password` menyimpan hash kata sandi.

Peran yang disiapkan meliputi Warga, Admin RT, Bendahara RT, dan Superadmin. Formulir login melayani Warga dan seluruh pengurus yang sudah memiliki akun; lihat pembagian akses terbaru di bagian akhir dokumen.

## Coba pengumuman

Untuk memasang migrasi tabel `pengumuman` pada `SiWargaDB` yang sudah ada, hentikan debug dan jalankan dari folder solusi:

```powershell
dotnet run --project .\SiWarga --configuration Release --launch-profile http -- --setup-db
```

Jalankan aplikasi dengan **F5**. Masuk sebagai Admin RT, buka **Pengumuman**, lalu pilih **Tambah Pengumuman**. Saat diterbitkan, judul dan tanggal tampil di beranda publik. Warga yang login bisa membaca isi lengkap di **Dashboard → Lihat Semua**. Admin dapat mengubah dan menghapus pengumuman dari daftar tersebut.

## Coba Bansos

Masuk sebagai Admin RT dan buka **Data Bansos**. Tambahkan program lewat **Tambah Program**, lalu gunakan **Tambah Penerima** untuk memilih warga aktif dari Data Penduduk. Status penyaluran bisa dipilih menjadi Menunggu penyaluran, Sudah diterima, atau Dibatalkan. Satu warga hanya memiliki satu catatan pada setiap program, yang dapat diperbarui lewat **Ubah**.

Halaman **Bansos & Data Warga** menampilkan program sesuai bulan pilihan, termasuk program yang belum memiliki tanggal. Nama penerima dan NIK hanya ditampilkan di halaman Admin. Ringkasan penduduk menghitung warga aktif dan warga aktif berusia minimal 60 tahun.

## Coba Galeri dan Denah RT (tahap 4)

1. Pasang migrasi terbaru dengan perintah `--setup-db` di atas, lalu jalankan aplikasi.
2. Masuk sebagai Admin RT. Buka **Dokumentasi**, pilih **Tambah Foto**, isi judul dan tanggal, lalu unggah JPG/PNG maksimal 5 MB. Foto dapat diubah atau dihapus melalui halaman konfirmasi.
3. Buka **Denah RT**. Unggah gambar denah untuk mengganti gambar lama. Gunakan **Tambah Lokasi** untuk menyimpan nama lokasi, kategori, dan keterangannya. Setiap lokasi dapat diubah atau dihapus.
4. Masuk sebagai Warga dan buka **Denah & Galeri**. Foto dan informasi lokasi yang disimpan admin tampil di halaman ini. Warga tidak memiliki akses untuk mengubahnya.

Tabel `galeri` dan `denah_lokasi` mengikuti kamus data SDD V2. Foto disimpan di `SiWarga/App_Data/Media`, di luar folder publik, dengan nama acak yang dicatat pada `galeri.path_foto`. Gambar denah pengganti disimpan sebagai berkas `denah` pada folder yang sama. Cadangkan folder media bersama database. SDD belum menyediakan kolom koordinat atau gambar pada `denah_lokasi`, sehingga informasi lokasi ditampilkan sebagai daftar pendamping gambar.

Hak akses operasional yang sudah diterapkan adalah Warga dan Admin RT. Login serta pembagian kewenangan Bendahara RT, pengurus inventaris, dan Superadmin dikerjakan pada tahap hak akses berikutnya.

## Sapa Pak RT dan Janji Temu (tahap 5)

Warga membuka menu Janji Temu, mengisi pertanyaan/keperluan serta usulan tanggal dan waktu WIB. Pengajuan tersimpan sebagai Menunggu dan tampil dalam riwayat akun pengaju saja. Pengurus membuka Janji Temu lalu Tindak Lanjut untuk mengganti jadwal dan status Menunggu, Terjadwal, Ditolak, atau Selesai. Pertemuan Terjadwal dapat ditandai Selesai setelah waktunya berlangsung. Pengajuan Ditolak/Selesai ditutup agar riwayat tetap terjaga.

SDD menetapkan satu tabel janji_temu dengan id_janji, id_user, keperluan, tanggal, waktu, status. Pesan kebutuhan disimpan dalam keperluan; tanggal/waktu wajib sesuai SDD. Percakapan tanpa jadwal dan balasan teks terpisah belum tersedia karena tidak memiliki kolom pada SDD. Tidak ada jadwal buka, nomor WhatsApp, atau lokasi pelayanan contoh yang dianggap sebagai data operasional.

Sistem menolak pengajuan aktif duplikat dari akun yang sama dan dua pertemuan Terjadwal pada tanggal/waktu mulai yang sama. Pemeriksaan ini belum menghitung durasi atau irisan rentang waktu karena durasi belum terdapat pada SDD. Akun pengaju ditentukan dari sesi login; isian user/status dari browser tidak dapat mengubah pemilik atau menyetujui pengajuan sendiri.

Pengujian SQL Server terpisah ada di tests/Appointment-Smoke.ps1. Pemeriksaan skema serta kebijakan Warga, Admin RT, Bendahara RT, Superadmin, dan anonim ada di tests/SchemaCheck.

## Kas RT (tahap 6)

1. Buka SiWarga.slnx dari repository tahap terbaru. Migrasi kas_transaksi dapat dipasang dengan perintah setup-db di atas.
2. Login sebagai Admin RT, buka Buku Kas dan Tambah Transaksi. Pilih jenis pemasukan/pengeluaran, kategori, tanggal dan nominal. Keterangan publik opsional; bukti JPG/PNG maksimal 5 MB opsional dan hanya dapat dibuka Admin RT.
3. Periksa dan centang konfirmasi transaksi sebelum Verifikasi dan Simpan. Hanya transaksi terkonfirmasi yang disimpan. SDD tidak menetapkan kolom status verifikasi terpisah.
4. Login sebagai Warga, buka Ringkasan Kas RT, dan pilih bulan. Saldo awal = seluruh pemasukan sebelum bulan tersebut dikurangi seluruh pengeluaran sebelumnya; saldo akhir = saldo awal + pemasukan bulan ini - pengeluaran bulan ini. Warga tidak dapat menambah transaksi atau membuka bukti.
5. Belum ada data transaksi nyata yang dimasukkan. Jika perlu saldo awal nyata, masukkan pemasukan/pengeluaran historis terverifikasi; jangan gunakan data contoh.

Uji integrasi kas dan regresi tahap sebelumnya: tests/Appointment-Smoke.ps1. Uji SQL Server skema dan kebijakan empat role: tests/SchemaCheck.

## Layanan E-Surat (tahap 7)

1. Jalankan aplikasi dari repository terbaru. Tiga tabel telah dimigrasikan, atau gunakan setup-db jika memasang database di komputer lain.
2. Login sebagai Warga, pilih Pengajuan Surat, pilih salah satu dari enam jenis, isi keperluan, dan unggah dokumen pendukung jika diperlukan. Jangan unggah dokumen identitas yang tidak dibutuhkan. Maksimal lima PDF/JPG/PNG, 5 MB per berkas.
3. Buka Riwayat Surat dan Detail untuk melihat status, waktu pengajuan, nomor surat bila diberikan admin, serta unduh lampiran sendiri.
4. Login Admin RT, buka Pelayanan Surat, pilih Detail. Periksa dokumen, lalu proses/setujui/tolak. Nomor surat dapat diisi untuk persetujuan. Keputusan akhir tidak dapat ditimpa.
5. Warga lain dan pengguna anonim tidak dapat membuka detail atau berkas milik pemohon. Dokumen di App_Data/LetterDocuments tidak boleh ditambahkan ke Git atau disajikan sebagai file statis. Cadangkan direktori itu bersama database.

Pengujian: tests/Appointment-Smoke.ps1 menjalankan regresi tahap 1–7 menggunakan database terisolasi. Pembagian hak akses Bendahara, Superadmin, dan pengurus lainnya tetap ditunda.


## Inventaris dan Peminjaman (tahap 8)

1. Buka `D:\Project\SiWarga-database-tahap-1-4\SiWarga.slnx` di Visual Studio. Migrasi `20261229000600_Inventory` menambah `inventaris` dan `peminjaman_inventaris`; gunakan `--setup-db` di atas jika memasang di komputer lain.
2. Login Admin RT → Inventaris → Tambah Barang. Isi nama, jumlah total (termasuk barang yang dipinjam), status dapat/tidak dapat dipinjam, dan keterangan kondisi opsional. Stok tersedia dihitung otomatis. Tidak ada barang atau peminjaman contoh yang ditambahkan pada database asli.
3. Login Warga → Inventaris & Peminjaman. Cari/pilih barang, isi jumlah dan tanggal pinjam (hari ini atau berikutnya, WIB), lalu Ajukan Peminjaman. Riwayat hanya menampilkan peminjaman warga tersebut. Pengajuan Menunggu belum menahan stok dan dapat dibatalkan pemiliknya.
4. Admin → Inventaris → Peminjaman Warga → Setujui atau Tolak. Persetujuan langsung menahan jumlah barang sampai pengembalian diperiksa, termasuk untuk tanggal pinjam mendatang. Jika stok sudah dipakai pengajuan lain, persetujuan ditolak. Tanggal lampau harus ditolak dan diajukan ulang; tidak ada penggantian tanggal secara diam-diam.
5. Setelah mengembalikan seluruh barang, warga mencentang konfirmasi lalu memilih Laporkan Pengembalian. Stok tetap ditahan. Admin memeriksa dan menerima barang, mencentang konfirmasi, lalu memilih Konfirmasi Dikembalikan. Admin juga dapat langsung mencatat pengembalian yang diterima. Status berubah menjadi Dikembalikan, tanggal kembali diisi otomatis WIB, dan stok tersedia lagi. Pengembalian sebagian belum didukung.
6. Barang dengan riwayat tidak dapat dihapus; ubah statusnya menjadi Tidak dapat dipinjam bila rusak/tidak digunakan. Jumlah total tidak dapat dikurangi di bawah jumlah yang belum dikembalikan. Barang tanpa riwayat dapat dihapus melalui halaman konfirmasi.

SDD V2 Tabel 14–15 memiliki lima kolom inventaris dan tujuh kolom peminjaman. `tanggal_kembali` dipakai sebagai tanggal pengembalian terkonfirmasi (NULL sebelumnya). SDD belum memiliki kolom satuan, keperluan peminjaman, atau tenggat terpisah; isian contoh tersebut tidak disimpan atau ditampilkan sebagai data operasional. Jadwal pengambilan dibicarakan dengan pengurus. Barang tidak tersedia tidak dapat diajukan/disetujui, tetapi pengembalian yang aktif tetap dapat dicatat.

Pengujian tahap 1–8 (database LocalDB sementara):

```powershell
dotnet build .\SiWarga -c Release -o .\SiWarga\obj\appointment-check
.\tests\Appointment-Smoke.ps1
dotnet run --project .\tests\SchemaCheck -c Release
```

`Inventory-Smoke.ps1` dipanggil dari `Appointment-Smoke.ps1`, menggunakan fixture akun dan database terisolasi yang sama. Uji meliputi data invalid/pemalsuan pemilik/status, riwayat sendiri, persetujuan bersamaan, stok tidak cukup, perubahan stok kedaluwarsa, konfirmasi pengembalian, pembatalan, penghapusan aman, akses role dan CSRF. Admin RT serta Warga diuji login/HTTP. Bendahara dan Superadmin hanya diuji kebijakan ASP.NET; login khusus dan pembagian kewenangannya tetap belum diterapkan.


## Ketentuan pendaftaran warga

- Kata sandi minimal 8 dan maksimal 128 karakter, termasuk pada pembuatan admin lewat setup database. Indikator kekuatan adalah saran di browser dan tidak menggantikan batas panjang di server.
- NIK harus tepat 16 digit 0–9. Aplikasi belum terhubung ke Dukcapil dan tidak mencocokkan otomatis nama/tanggal lahir dengan layanan nasional.
- NIK yang sudah terhubung ke akun Menunggu/Disetujui tidak dapat membuat akun kedua. Pesan menyebut bahwa NIK sudah dipakai akun; periksa akun/statusnya melalui Admin RT.
- Bila NIK sudah ada pada data penduduk RT tetapi belum memiliki akun aktif/menunggu, pendaftaran bisa menggunakan catatan tersebut tanpa syarat kesamaan nama/tanggal lahir otomatis. Data master penduduk tetap dipertahankan; perubahan biodata dilakukan oleh Admin RT. Akun tetap berstatus Menunggu, dan warga nonaktif tetap memerlukan pengaktifan oleh admin sebelum persetujuan/login.
- Nomor telepon: 8–14 angka dengan tanda + opsional hanya di awal. Contoh: 081234567890 atau +6281234567890. Spasi, tanda hubung, dan kurung dirapikan sebelum disimpan agar sesuai kolom no_telepon varchar(15). Ini memeriksa format, bukan memastikan nomor aktif atau milik pendaftar.

Regresi aturan baru terdapat di tests/Registration-Rules-Smoke.ps1, dipanggil dari tests/Appointment-Smoke.ps1 menggunakan database LocalDB terisolasi.


## Profil, galeri publik, notifikasi, dan akses pengurus

Perubahan ini menambahkan tiga tabel pendukung (`user_profiles`, `app_notifications`, `notification_reads`) melalui migrasi `20261229000700_AccountExperience`. Lima belas tabel operasional SDD tetap dipertahankan. Role tambahan: Pengurus Inventaris dan Sekretaris. Database asli tidak diberi akun pengurus atau transaksi contoh.

### Pengaturan akun

Klik foto/inisial dan nama di kanan atas untuk membuka dropdown **Pengaturan akun** atau **Keluar (Logout)**. Warga dan seluruh peran pengurus dapat mengubah nama tampilan, nomor telepon, email, serta foto profil JPG/PNG maksimal 5 MB. Mengubah email memerlukan kata sandi saat ini; email harus unik. Nama tampilan tidak mengganti nama/NIK pada master penduduk. Nomor telepon warga disinkronkan ke data kontak warga sendiri. Foto profil hanya disajikan kepada akun pemilik melalui endpoint terautentikasi; mengganti/menghapus foto membersihkan berkas lama. Validasi gambar memeriksa format dan signature dasar, bukan pemindaian malware.

### Foto kegiatan sebelum login

Foto pada menu Dokumentasi otomatis muncul pada kartu Dokumentasi Kegiatan di beranda publik. **Lihat Semua Dokumentasi** membuka galeri publik. Hanya foto yang tercatat pada tabel galeri dapat diakses tanpa login; dokumen surat, bukti kas, dan foto profil tetap terlindungi.

### Notifikasi

- Titik merah menunjukkan ada notifikasi belum dibaca untuk akun tersebut. Tidak ada pesan atau jumlah contoh.
- Membuka panel menandai notifikasi yang benar-benar ditampilkan sebagai dibaca. Klik **Lihat semua** untuk notifikasi lebih lama; daftar dapat ditandai dibaca per halaman. Membuka sebuah notifikasi menuju halaman modul terkait dan menyimpan status bacanya.
- Status baca disimpan per akun di SQL Server, sehingga tidak bergantung pada browser. Notifikasi baru yang masuk sesudah panel dibuka tetap belum dibaca.
- Pembaruan diperiksa setiap 30 detik ketika halaman aktif. Tab tersembunyi tidak mengirim polling; ketika dibuka kembali, sistem memeriksa pembaruan.
- Warga menerima pembaruan surat miliknya, janji temu, hasil peminjaman/pengembalian, kepesertaan/penyaluran bansos, serta informasi umum pengumuman, program bansos, galeri dan kas. Data pribadi atau permohonan warga lain tidak masuk feed miliknya.
- Pengurus menerima aktivitas sesuai modul yang boleh diakses. Ketua RT mencakup semua modul; pengurus inventaris hanya peminjaman/pengembalian; bendahara kas; sekretaris administrasi dan publikasi. Pengaturan teknis dibatasi untuk Admin RT dan Superadmin. Tidak ada notifikasi teknis buatan bila tidak ada kejadian terkait.
- Pada pemasangan awal, notifikasi dibuat untuk permohonan nyata yang masih menunggu penanganan. Perubahan berikutnya dicatat ketika transaksi aplikasi berhasil disimpan; tidak dibuat riwayat status lampau yang tidak pernah tercatat.

### Pembagian akses yang disetujui

| Pilihan login | Role | Modul |
|---|---|---|
| Warga | Warga | Layanan dan riwayat miliknya |
| Admin | Admin RT / Ketua RT | Seluruh modul |
| Admin | Pengurus Inventaris | Inventaris dan peminjaman |
| Admin | Bendahara RT | Kas |
| Admin | Sekretaris | Verifikasi akun, data warga, surat, janji temu, bansos, pengumuman, galeri, denah |
| Admin | Superadmin | Halaman pengaturan teknis dan profil akun sendiri |

Semua akun tetap dapat mengatur profilnya sendiri. Pembatasan berlaku di server untuk GET, POST, dokumen, serta feed notifikasi; menyembunyikan menu bukan satu-satunya pemeriksaan. Perubahan role atau penonaktifan akun diberlakukan pada permintaan berikutnya, termasuk sesi yang sudah login. Role tambahan disiapkan sebagai katalog; pembuatan akun pengurus nyata dilakukan terpisah oleh pengelola.

Pengujian tambahan: `tests/Experience-Smoke.ps1` dipanggil oleh `tests/Appointment-Smoke.ps1`, menggunakan database/media dan akun uji terpisah. Pengujian browser memakai `tests/experience-browser-smoke.cjs`; instalasi Playwright lokal diperlukan untuk menjalankan bagian browser. Tidak ada kredensial akun nyata yang diperlukan oleh fixture.

## PDF surat otomatis

1. Warga mengajukan surat seperti biasa. Admin RT atau Sekretaris memeriksa pengajuan melalui Pelayanan Surat.
2. Saat memilih **Setujui**, PDF A4 dibuat otomatis dalam transaksi yang sama dengan persetujuan dan notifikasi. Nomor surat dapat diisi sesuai pembukuan RT; jika dikosongkan, nomor otomatis menggunakan format `0001/RT02/12/2026` (ID pengajuan, bulan dan tahun penerbitan WIB). ID pengajuan tidak direset setiap tahun. Nomor tetap unik.
3. Setelah disetujui, warga membuka Detail Surat dan memilih **Unduh Surat PDF**. Admin RT/Sekretaris juga dapat mengunduh dari Tinjau Surat. Cetak berkas PDF dari pembaca PDF untuk tanda tangan Ketua RT.
4. Untuk pengajuan yang sudah disetujui sebelum fitur ini terpasang, pengurus memilih **Buat PDF Surat** pada detail. Permintaan berulang tidak menimpa dokumen yang sudah diterbitkan. Pengajuan Menunggu/Diproses/Ditolak tidak dapat diterbitkan melalui tombol tersebut.
5. PDF asli disimpan sekali dalam tabel pendukung `letter_issues` bersama waktu terbit UTC, sehingga perubahan biodata atau kop sesudahnya tidak mengubah dokumen lama. Unduhan hanya untuk pemohon aktif dan Admin RT/Sekretaris yang berwenang; bukan file statis publik. Cadangan database mencakup PDF terbit, sedangkan dokumen pendukung dan foto tetap memerlukan cadangan App_Data.

Format awal menggunakan kop Pengurus RT 02, jenis surat, nomor, identitas **pemohon** dari master warga, keperluan yang ditulis pemohon, tanggal terbit WIB, dan ruang tanda tangan manual Ketua RT. Keenam jenis memakai format umum ini. Surat kelahiran/kematian belum memiliki kolom terpisah untuk nama bayi/almarhum, orang tua, tempat/waktu kejadian; isi rincian yang diperlukan dalam keperluan dan periksa sebelum menyetujui. Tidak ada data wilayah, nama penandatangan, cap, atau tanda tangan yang dikarang. PDF belum memuat tanda tangan elektronik.

Kop baru dapat diatur melalui bagian `Letters` pada `SiWarga/appsettings.json`: `OfficeName`, `RegionName`, `OfficeAddress`, dan `SignerName`. Nilai wilayah/alamat kantor/nama Ketua RT awal kosong. Mengubah konfigurasi memerlukan restart dan berlaku untuk penerbitan berikutnya. Renderer memakai PDFsharp-MigraDoc 6.2.4 dan font standar Windows yang ditanam di PDF; deployment Linux memerlukan font resolver tersendiri sebelum digunakan.

Migrasi `20261230000100_LetterPdf` hanya menambah `letter_issues`, tanpa mengubah 15 tabel operasional SDD atau mengisi data pengajuan. Jalankan setup-db sebelum aplikasi versi ini digunakan di komputer lain. Tes: `tests/LetterPdf-Smoke.ps1` dipanggil regresi utama; `tests/LetterPdfCheck` menghasilkan contoh keenam jenis dan surat panjang untuk pemeriksaan render; `tests/letter-pdf-browser-smoke.cjs` memeriksa unduh nyata pada browser/ponsel.

## Masuk sebagai Superadmin

Pada halaman login pilih **Admin**, lalu gunakan username/kata sandi milik akun dengan role **Superadmin**. Role dibaca dari database; tidak dipilih bebas pada halaman login. Akun Admin RT/Ketua RT tidak otomatis menjadi Superadmin. Mengikuti pembagian akses yang disetujui, Superadmin mengakses halaman teknis dan profil sendiri, sedangkan persetujuan/unduh surat dilakukan Admin RT atau Sekretaris. Halaman teknis masih berupa panduan pemeliharaan; belum ada menu pengelolaan akun pengurus.

Untuk membuat akun Superadmin nyata, pemilik proyek dapat menjalankan perintah berikut dari PowerShell pada komputer proyek, lalu mengisi username, email unik, dan kata sandi pilihan sendiri (8–128 karakter). Saat diketik secara interaktif kata sandi tidak ditampilkan. Tidak ada akun/password Superadmin bawaan atau promosi otomatis akun lama.

```powershell
cd D:\Project\SiWarga-database-tahap-1-4\SiWarga
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet .\bin\LocalDebug\net10.0\SiWarga.dll --create-superadmin
```

Perintah tersebut ditujukan untuk pemilik komputer/server proyek, bukan endpoint web publik. Jangan memasukkan password hash ke form login; gunakan kata sandi asli. Migrasi/setup biasa tidak membuat akun baru. Pengujian pembuatan dan login Superadmin dilakukan hanya pada database terisolasi.

## Animasi ringan GSAP

GSAP core 3.15.1 dibundel lokal ke `wwwroot/js/site.js`, yang sudah dipakai ketiga layout. Tidak ada CDN atau permintaan jaringan tambahan saat halaman dibuka. Tidak ada plugin scroll atau animasi berulang. Judul, hero, dan kartu ringkasan yang tampak di layar masuk perlahan dari jarak 8 px dengan opacity 0.88 ke 1, selama 0.32 detik per elemen; jeda antar elemen 0.035 detik. Maksimal delapan elemen pada desktop dan empat pada ponsel. Tabel, isi form, dropdown/notifikasi, dan ikon bel tidak diberi animasi terus-menerus.

Preferensi sistem `prefers-reduced-motion: reduce` menonaktifkan entrance sepenuhnya. Konten terlihat normal tanpa JavaScript/GSAP, elemen di luar layar tidak disembunyikan, dan klik/ketikan/fokus menyelesaikan gerakan seketika agar tombol dan isian stabil. Pergantian preferensi serta keluar halaman mengembalikan style awal.

Sumber lokal:

- `SiWarga/ClientAssets/site-interactions.js`: interaksi lama yang dipertahankan tanpa perubahan.
- `SiWarga/ClientAssets/gsap.min.js`: GSAP core resmi dengan license header asli.
- `SiWarga/ClientAssets/motion.js`: animasi entrance.

Jika mengubah salah satu sumber, dari root proyek jalankan `powershell -File .\scripts\Build-ClientBundle.ps1` untuk memperbarui `wwwroot/js/site.js`. Jangan mengedit hasil bundle secara terpisah. Build/publish aplikasi seperti biasa untuk menyegarkan manifest aset pada deployment. File yang disajikan ke browser tetap satu `site.js`.

Pemeriksaan sintaks bundle dan pengujian fixture statis mandiri lulus untuk desktop/ponsel, reduced motion, preferensi berubah, fokus isian, konten di luar layar, dan library yang tidak tersedia. Fixture ini tidak memuat aplikasi/database atau skrip interaksi lama; pengujian keseluruhan aplikasi setelah perubahan ini belum dijalankan. Tidak ada perubahan pada login, role, data, atau skema database dalam pemasangan animasi ini.
