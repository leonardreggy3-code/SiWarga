# Mencoba akun dan data penduduk SiWarga

Salinan ini memakai SQL Server LocalDB dengan instance `(localdb)\MSSQLLocalDB` dan database `SiWargaDB`. Koneksi memakai akun Windows yang menjalankan Visual Studio. Jika memakai instance lain, ubah bagian `Server=` di `SiWarga/appsettings.Development.json`.

## Siapkan database dan Admin RT

Dari folder yang berisi `SiWarga.slnx`, jalankan di terminal PowerShell:

```powershell
dotnet run --project .\SiWarga --configuration Release --launch-profile http -- --setup-db --create-admin
```

Perintah ini memasang migrasi dan meminta username, email, serta kata sandi Admin RT. Akun admin bisa langsung dipakai. Jika database sudah berisi akun Admin RT, pakai akun tersebut. Untuk menjalankan migrasi saja, hapus argumen `--create-admin`.

## Coba alur akun warga

1. Buka `SiWarga.slnx` dari folder `siwarga-akun-warga` di Visual Studio dan jalankan dengan **F5**. Profil `http` memakai `http://localhost:5253`.
2. Buka **Daftar** dan isi data uji. Gunakan NIK 16 digit dan email fiktif saat mencoba.
3. Masuk dengan pilihan **Admin**, buka **Verifikasi Akun**, lalu setujui pendaftaran.
4. Keluar dari Admin dan masuk kembali dengan pilihan **Warga** serta username yang baru didaftarkan.
5. Dari akun Admin, buka **Data Penduduk** untuk melihat, mencari, menambah, atau mengubah data.

Untuk melihat penyimpanannya di Visual Studio, buka **View → SQL Server Object Explorer → Databases → SiWargaDB → Tables**. Klik kanan tabel `roles`, `warga`, atau `users` lalu pilih **View Data**. Kolom `password` menyimpan hash kata sandi.

Peran yang disiapkan meliputi Warga, Admin RT, Bendahara RT, dan Superadmin. Formulir login untuk tahap ini melayani Warga dan Admin RT.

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
