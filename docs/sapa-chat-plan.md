# Pemisahan Sapa Pak RT dan Janji Temu

Tujuan: chat pribadi dua arah warga–Ketua RT mempunyai menu, penyimpanan, dan notifikasi sendiri. Janji Temu hanya untuk jadwal pertemuan; seluruh data lama dipertahankan.

Pelaksanaan dilanjutkan sesuai permintaan pengguna di checkout fitur yang sudah terpisah. Salinan kerja ini dipakai untuk pengujian sebelum pemasangan ke checkout aktif.

- [x] Uji awal membuktikan rute dan tabel chat belum ada.
- [x] Tambah tabel percakapan/pesan, pemilik per akun, dan status baca per pengguna. Migrasi hanya menambah tabel.
- [x] Tambah pengiriman, riwayat, balasan Ketua RT, pembatasan akses, validasi server, CSRF, dan notifikasi.
- [x] Pisahkan navigasi dan formulir Janji Temu; chat teks responsif dengan pembaruan berkala, fokus terjaga, dan riwayat bertahap.
- [x] Uji integrasi SQL Server dan browser: dua arah, privasi, role, pesan aman, duplikasi, notifikasi, serta regresi jadwal.
- [x] Tinjau perubahan, cadangkan sumber/database, pasang ke checkout aktif dan periksa kembali. Tidak menerbitkan ke GitHub tanpa permintaan baru.

Keputusan: hanya Admin RT (Ketua RT) yang membalas chat; Sekretaris tetap boleh mengelola jadwal. Chat tidak memindahkan isi janji temu lama. Isi pesan maksimum 2.000 karakter, polling 5 detik pada tab aktif. Tidak menambah unggahan atau panggilan.

Pemeriksaan akhir terpisah menemukan permintaan macet dapat mengunci composer. Uji browser baru membuktikan kegagalan, lalu batas waktu 12 detik memperbaikinya; draf/kunci retry tetap dipertahankan. Daftar percakapan juga direkonsiliasi sesuai urutan hasil, dengan penundaan pemindahan node saat tautan sedang mendapat fokus. Seluruh suite lulus kembali setelah kedua perbaikan. Kode sumber dan backup database diverifikasi sebelum pemasangan.

Pemasangan: seluruh berkas terverifikasi dipasang ke `D:\Project\SiWarga-database-tahap-1-4`; build Debug berhasil, migrasi `20270101000100_SapaChat` terpasang di SiWargaDB. Jumlah baris seluruh tabel lama sama sebelum/sesudah; ketiga tabel chat masih kosong. Backup database COPY_ONLY + CHECKSUM lulus RESTORE VERIFYONLY. Aplikasi terbaru berjalan di HTTPS 7170; login publik dapat dimuat dan rute chat anonim dialihkan ke login. Tidak membuat akun/pesan uji pada database utama dan tidak melakukan commit/push baru.
