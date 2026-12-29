$ErrorActionPreference = 'Stop'
$siwargaApp = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\SiWarga'))
$binary = Join-Path $siwargaApp 'obj\appointment-check\SiWarga.dll'
$database = 'SiWargaJanjiUji_' + [Guid]::NewGuid().ToString('N')
$baseUrl = 'http://localhost:5274'
$previousMedia = $env:Media__Directory
$env:Media__Directory = Join-Path $siwargaApp ("obj\gallery-media-" + [Guid]::NewGuid().ToString("N"))
$previousConnection = $env:ConnectionStrings__SiWarga
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousUrls = $env:ASPNETCORE_URLS
$env:ConnectionStrings__SiWarga = "Server=(localdb)\MSSQLLocalDB;Database=$database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = $baseUrl
$adminPassword = [Guid]::NewGuid().ToString('N')
$residentPassword = [Guid]::NewGuid().ToString('N')
$processForTest = $null
$databaseReady = $false

function Check([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}

function Post-Form($path, $page, $session, [hashtable]$fields) {
    $token = [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
    Check ($token.Length -gt 0) "Missing anti-forgery token for $path."
    $fields['__RequestVerificationToken'] = $token
    return Invoke-WebRequest "$baseUrl/$path" -Method Post -WebSession $session -Body $fields -MaximumRedirection 10
}

Push-Location $siwargaApp
try {
    @('admin_pengumuman_uji','admin_pengumuman@example.com',$adminPassword) | & dotnet $binary --setup-db --create-admin | Out-Null
    Check ($LASTEXITCODE -eq 0) 'The isolated SQL Server database and admin could not be created.'
    $databaseReady = $true

    $processForTest = Start-Process dotnet -ArgumentList 'obj\appointment-check\SiWarga.dll' -WorkingDirectory $siwargaApp -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $PSScriptRoot 'pengumuman-uat.out.log') -RedirectStandardError (Join-Path $PSScriptRoot 'pengumuman-uat.err.log')
    for ($attempt = 0; $attempt -lt 25; $attempt++) {
        try {
            $adminLogin = Invoke-WebRequest "$baseUrl/Account/Login" -SessionVariable adminSession -TimeoutSec 2
            break
        } catch { Start-Sleep -Milliseconds 300 }
    }
    Check ($null -ne $adminLogin) 'The isolated HTTP application did not start.'
    $response = Post-Form 'Account/Login' $adminLogin $adminSession @{
        Username = 'admin_pengumuman_uji'; Password = $adminPassword; LoginRole = 'admin'
    }
    Check ($response.Content -match 'Dashboard Admin') 'Admin login failed.'
    Write-Output 'PASS: LocalDB migrations and Admin RT login.'

    $publicInitial = Invoke-WebRequest "$baseUrl/"
    Check ($publicInitial.Content -match 'Belum ada pengumuman') 'A database with no announcements should display the empty state.'
    $form = Invoke-WebRequest "$baseUrl/Pengurus/UbahPengumuman" -WebSession $adminSession
    $invalid = Post-Form 'Pengurus/UbahPengumuman' $form $adminSession @{
        Id = 0; Title = ' '; Body = ' '; PublishedOn = '2026-01-01'
    }
    Check ($invalid.Content -match 'Masukkan judul pengumuman') 'The server accepted a whitespace-only announcement.'
    $adminList = Post-Form 'Pengurus/UbahPengumuman' $form $adminSession @{
        Id = 0; Title = 'Pengumuman Integrasi Uji'; Body = '<i>ISI_UTUH_UJI</i>'; PublishedOn = '2026-01-01'
    }
    Check ($adminList.Content -match 'Pengumuman diterbitkan' -and $adminList.Content -match 'Pengumuman Integrasi Uji') 'Published announcement not found on admin list.'
    $id = [regex]::Match($adminList.Content, '/Pengurus/UbahPengumuman/(\d+)').Groups[1].Value
    Check ($id.Length -gt 0) 'Published announcement has no edit link.'
    $public = Invoke-WebRequest "$baseUrl/"
    Check ($public.Content -match 'Pengumuman Integrasi Uji' -and $public.Content -notmatch 'ISI_UTUH_UJI') 'Public page must show the title and withhold the full body.'
    Write-Output 'PASS: Publish, server validation and public preview.'

    $registration = Invoke-WebRequest "$baseUrl/Account/Daftar" -SessionVariable residentSession
    $created = Post-Form 'Account/Daftar' $registration $residentSession @{
        Nik = '0000000000000123'; Name = 'Warga Pengumuman Uji'; Address = 'Alamat Uji'
        Phone = '081234567890'; BirthDate = '2000-01-01'; Email = 'warga_pengumuman@example.com'
        Username = 'warga_pengumuman_uji'; Password = $residentPassword; ConfirmPassword = $residentPassword
    }
    Check ($created.Content -match 'Pendaftaran tersimpan') 'Resident registration failed.'
    $review = Invoke-WebRequest "$baseUrl/Pengurus/VerifikasiAkun" -WebSession $adminSession
    $residentAccountId = [regex]::Match($review.Content, 'name="id" value="(\d+)"').Groups[1].Value
    Check ($residentAccountId.Length -gt 0) 'Pending resident account is missing.'
    Post-Form 'Pengurus/PutuskanAkun' $review $adminSession @{ id = $residentAccountId; keputusan = 'approved' } | Out-Null
    $residentLogin = Invoke-WebRequest "$baseUrl/Account/Login" -WebSession $residentSession
    $dashboard = Post-Form 'Account/Login' $residentLogin $residentSession @{
        Username = 'warga_pengumuman_uji'; Password = $residentPassword; LoginRole = 'warga'
    }
    Check ($dashboard.Content -match 'Pengumuman Integrasi Uji' -and $dashboard.Content -match '&lt;i&gt;ISI_UTUH_UJI&lt;/i&gt;') 'Resident dashboard must display the text safely.'
    $archive = Invoke-WebRequest "$baseUrl/Warga/Pengumuman" -WebSession $residentSession
    Check ($archive.Content -match 'Pengumuman Integrasi Uji') 'The full resident announcement list is missing the published entry.'
    $forbidden = Invoke-WebRequest "$baseUrl/Pengurus/UbahPengumuman/$id" -WebSession $residentSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($forbidden.StatusCode -eq 302 -and $forbidden.Headers.Location -match '/Account/AksesDitolak') 'Residents must not be able to edit announcements.'
    Write-Output 'PASS: Resident read access, HTML encoding and Admin-only editing.'


    $aidForm = Invoke-WebRequest "$baseUrl/Pengurus/UbahBansos" -WebSession $adminSession
    $aidDate = [DateTime]::UtcNow.AddHours(7).ToString('yyyy-MM-dd')
    $aidList = Post-Form 'Pengurus/UbahBansos' $aidForm $adminSession @{
        Id = 0; Name = 'Program Bantuan Uji'; Description = 'Informasi penyaluran uji'; DistributionDate = $aidDate
    }
    Check ($aidList.Content -match 'Program bansos tersimpan') 'Aid creation failed.'
    $aidId = [regex]::Match($aidList.Content, '/Pengurus/UbahBansos/(\d+)').Groups[1].Value
    Check ($aidId.Length -gt 0) 'Aid program id missing.'
    $recipientForm = Invoke-WebRequest "$baseUrl/Pengurus/UbahPenerimaBansos" -WebSession $adminSession
    $residentId = [regex]::Match($recipientForm.Content, '<option value="(\d+)">Warga Pengumuman Uji').Groups[1].Value
    Check ($residentId.Length -gt 0) 'Active resident choices missing.'
    $savedRecipient = Post-Form 'Pengurus/UbahPenerimaBansos' $recipientForm $adminSession @{
        Id = 0; AidId = $aidId; ResidentId = $residentId; Status = 'pending'
    }
    Check ($savedRecipient.Content -match 'Data penerima bansos tersimpan') 'Recipient creation failed.'
    $duplicate = Post-Form 'Pengurus/UbahPenerimaBansos' $recipientForm $adminSession @{
        Id = 0; AidId = $aidId; ResidentId = $residentId; Status = 'pending'
    }
    Check ($duplicate.Content -match 'Warga sudah terdaftar') 'Duplicate recipient was accepted.'
    $invalidRecipient = Post-Form 'Pengurus/UbahPenerimaBansos' $recipientForm $adminSession @{
        Id = 0; AidId = 2147483647; ResidentId = $residentId; Status = 'pending'
    }
    Check ($invalidRecipient.Content -match 'Program bansos tidak ditemukan') 'Invalid foreign key was accepted.'
    $recipientId = [regex]::Match($savedRecipient.Content, '/Pengurus/UbahPenerimaBansos/(\d+)').Groups[1].Value
    $editRecipient = Invoke-WebRequest "$baseUrl/Pengurus/UbahPenerimaBansos/$recipientId" -WebSession $adminSession
    $received = Post-Form 'Pengurus/UbahPenerimaBansos' $editRecipient $adminSession @{
        Id = $recipientId; AidId = $aidId; ResidentId = $residentId; Status = 'received'
    }
    Check ($received.Content -match 'Sudah diterima') 'Recipient status update failed.'
    $residentAid = Invoke-WebRequest "$baseUrl/Warga/Bansos" -WebSession $residentSession
    Check ($residentAid.Content -match 'Program Bantuan Uji' -and $residentAid.Content -notmatch '0000000000000123') 'Resident aid page missing program or revealing NIK.'
    $forbiddenAid = Invoke-WebRequest "$baseUrl/Pengurus/DataBansos" -WebSession $residentSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($forbiddenAid.StatusCode -eq 302 -and $forbiddenAid.Headers.Location -match '/Account/AksesDitolak') 'A resident can access aid recipient records.'
    Write-Output 'PASS: Bansos creation, recipient links, duplicate protection, invalid foreign key, status update and resident access.'

    # Database-backed gallery and map workflow. Uses only the isolated test database/media directory.
    $galleryForm = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi" -WebSession $adminSession
    $testImage = Join-Path $env:Media__Directory 'fixture.png'
    New-Item -ItemType Directory -Path $env:Media__Directory -Force | Out-Null
    [IO.File]::WriteAllBytes($testImage, [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aX1cAAAAASUVORK5CYII='))
    $token = [regex]::Match($galleryForm.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
    $missingPhoto = Post-Form 'Pengurus/UbahDokumentasi' $galleryForm $adminSession @{ Id=0; Title='Foto Uji'; TakenOn='2026-01-01' }
    Check ($missingPhoto.Content -match 'Pilih foto kegiatan') 'A new gallery entry was saved without a photo.'
    $badImage = Join-Path $env:Media__Directory 'invalid.png'
    [IO.File]::WriteAllText($badImage, '<html>This is not a PNG image</html>')
    $invalidUpload = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi" -Method Post -WebSession $adminSession -Form @{
        Id='0'; Title='Foto Uji'; TakenOn='2026-01-01'; Photo=Get-Item $badImage; __RequestVerificationToken=$token
    }
    Check ($invalidUpload.Content -match 'Isi berkas tidak sesuai') 'A disguised image was accepted.'
    $tooLarge = Join-Path $env:Media__Directory 'large.png'
    [IO.File]::WriteAllBytes($tooLarge, (New-Object byte[] (5 * 1024 * 1024 + 1)))
    $oversized = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi" -Method Post -WebSession $adminSession -Form @{
        Id='0'; Title='Foto Uji'; TakenOn='2026-01-01'; Photo=Get-Item $tooLarge; __RequestVerificationToken=$token
    }
    Check ($oversized.Content -match 'maksimal 5 MB') 'An oversized image was accepted.'
    $photos = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi" -Method Post -WebSession $adminSession -Form @{
        Id='0'; Title='Galeri Integrasi Uji'; Description='<script>galeri_uji</script>'; TakenOn='2026-01-01'; Photo=Get-Item $testImage; __RequestVerificationToken=$token
    }
    Check ($photos.Content -match 'Dokumentasi tersimpan') 'Gallery upload failed.'
    $photoId = [regex]::Match($photos.Content, '/Pengurus/UbahDokumentasi/(\d+)').Groups[1].Value
    Check ($photoId.Length -gt 0) 'The gallery entry has no ID.'
    $media = Invoke-WebRequest "$baseUrl/Media/Foto/$photoId" -WebSession $residentSession
    Check ($media.Headers['Content-Type'] -match 'image/png' -and $media.RawContentLength -eq (Get-Item $testImage).Length) 'A resident cannot read the stored gallery image.'
    $publicMedia = Invoke-WebRequest "$baseUrl/Media/Foto/$photoId" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($publicMedia.StatusCode -eq 302 -and $publicMedia.Headers.Location -match '/Account/Login') 'Anonymous access to gallery media must require login.'
    $residentGallery = Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -WebSession $residentSession
    Check ($residentGallery.Content -match 'Galeri Integrasi Uji' -and $residentGallery.Content -match '&lt;script&gt;galeri_uji&lt;/script&gt;') 'The resident gallery does not show stored, HTML-encoded text.'
    $photoEdit = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi/$photoId" -WebSession $adminSession
    $editedPhoto = Post-Form 'Pengurus/UbahDokumentasi' $photoEdit $adminSession @{ Id=$photoId; Title='Galeri Setelah Ubah'; Description='Kegiatan warga'; TakenOn='2026-02-02' }
    Check ($editedPhoto.Content -match 'Galeri Setelah Ubah') 'Gallery metadata edit failed.'
    $photoEdit = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi/$photoId" -WebSession $adminSession
    $token = [regex]::Match($photoEdit.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
    $photoCountBefore = @(Get-ChildItem $env:Media__Directory -File | Where-Object Name -Match '^[a-f0-9]{32}\.(png|jpg)$').Count
    $replacement = Invoke-WebRequest "$baseUrl/Pengurus/UbahDokumentasi" -Method Post -WebSession $adminSession -Form @{
        Id=$photoId; Title='Galeri Setelah Ubah'; TakenOn='2026-02-02'; Photo=Get-Item $testImage; __RequestVerificationToken=$token
    }
    $photoCountAfter = @(Get-ChildItem $env:Media__Directory -File | Where-Object Name -Match '^[a-f0-9]{32}\.(png|jpg)$').Count
    Check ($replacement.Content -match 'Dokumentasi tersimpan' -and $photoCountBefore -eq 1 -and $photoCountAfter -eq 1) 'Image replacement did not remove the old file.'
    Write-Output 'PASS: Gallery upload, persistence, image read, metadata edit, image replacement, escaped text, missing/invalid/oversized file rejection.'

    $mapPage = Invoke-WebRequest "$baseUrl/Pengurus/DenahRt" -WebSession $adminSession
    $mapToken = [regex]::Match($mapPage.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
    $updatedMap = Invoke-WebRequest "$baseUrl/Pengurus/GantiDenah" -Method Post -WebSession $adminSession -Form @{
        photo=Get-Item $testImage; __RequestVerificationToken=$mapToken
    }
    Check ($updatedMap.Content -match 'Gambar denah tersimpan') 'Map upload failed.'
    $mapMedia = Invoke-WebRequest "$baseUrl/Media/Denah" -WebSession $residentSession
    Check ($mapMedia.RawContentLength -eq (Get-Item $testImage).Length) 'The uploaded map is not visible to residents.'
    $locationForm = Invoke-WebRequest "$baseUrl/Pengurus/UbahLokasi" -WebSession $adminSession
    $invalidLocation = Post-Form 'Pengurus/UbahLokasi' $locationForm $adminSession @{ Id=0; Name=' '; Category=' '; Description='' }
    Check ($invalidLocation.Content -match 'Masukkan nama lokasi' -and $invalidLocation.Content -match 'Masukkan kategori lokasi') 'Blank location metadata was accepted.'
    $locations = Post-Form 'Pengurus/UbahLokasi' $locationForm $adminSession @{ Id=0; Name='Balai Uji'; Category='Fasilitas umum'; Description='<b>Lokasi Uji</b>' }
    Check ($locations.Content -match 'Lokasi tersimpan') 'Location create failed.'
    $locationId = [regex]::Match($locations.Content, '/Pengurus/UbahLokasi/(\d+)').Groups[1].Value
    Check ($locationId.Length -gt 0) 'Location ID not found.'
    $residentMap = Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -WebSession $residentSession
    Check ($residentMap.Content -match 'Balai Uji' -and $residentMap.Content -match '&lt;b&gt;Lokasi Uji&lt;/b&gt;') 'Stored location not visible safely to resident.'
    $locationEdit = Invoke-WebRequest "$baseUrl/Pengurus/UbahLokasi/$locationId" -WebSession $adminSession
    Post-Form 'Pengurus/UbahLokasi' $locationEdit $adminSession @{ Id=$locationId; Name='Balai Setelah Ubah'; Category='Balai'; Description='Dekat pintu masuk' } | Out-Null
    Check ((Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -WebSession $residentSession).Content -match 'Balai Setelah Ubah') 'Location edit not visible to resident.'
    Write-Output 'PASS: Map replacement, location create/edit, required field validation, resident read access.'

    $residentToken = [regex]::Match($dashboard.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
    foreach ($path in @('Pengurus/Dokumentasi','Pengurus/UbahDokumentasi',"Pengurus/HapusDokumentasi/$photoId",'Pengurus/DenahRt','Pengurus/UbahLokasi',"Pengurus/HapusLokasi/$locationId")) {
        $blocked = Invoke-WebRequest "$baseUrl/$path" -WebSession $residentSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        Check ($blocked.StatusCode -eq 302 -and $blocked.Headers.Location -match '/Account/AksesDitolak') "Resident accessed $path."
        $anonymous = Invoke-WebRequest "$baseUrl/$path" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        Check ($anonymous.StatusCode -eq 302 -and $anonymous.Headers.Location -match '/Account/Login') "Anonymous user accessed $path."
    }
    foreach ($path in @('Pengurus/UbahDokumentasi','Pengurus/UbahLokasi','Pengurus/GantiDenah',"Pengurus/HapusDokumentasi/$photoId","Pengurus/HapusLokasi/$locationId")) {
        $blockedPost = Invoke-WebRequest "$baseUrl/$path" -Method Post -WebSession $residentSession -Body @{__RequestVerificationToken=$residentToken; Id=$locationId; Name='TIDAK BOLEH'; Category='Uji'} -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        Check ($blockedPost.StatusCode -eq 302 -and $blockedPost.Headers.Location -match '/Account/AksesDitolak') "Resident POST reached $path."
    }
    $residentAnonymous = Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($residentAnonymous.StatusCode -eq 302 -and $residentAnonymous.Headers.Location -match '/Account/Login') 'Anonymous resident page access was allowed.'
    Write-Output 'PASS: Resident and anonymous GET/POST permissions for gallery, map and location management.'

    foreach ($endpoint in @("HapusDokumentasi/$photoId", "HapusLokasi/$locationId")) {
        $confirmation = Invoke-WebRequest "$baseUrl/Pengurus/$endpoint" -WebSession $adminSession
        $beforeDelete = Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -WebSession $residentSession
        $name = if ($endpoint.StartsWith('HapusDokumentasi')) { 'Galeri Setelah Ubah' } else { 'Balai Setelah Ubah' }
        Check ($beforeDelete.Content -match $name) 'The delete confirmation GET changed data.'
        $csrf = Invoke-WebRequest "$baseUrl/Pengurus/$endpoint" -Method Post -WebSession $adminSession -SkipHttpErrorCheck
        Check ($csrf.StatusCode -eq 400) 'A deletion did not require anti-forgery token.'
        Post-Form "Pengurus/$endpoint" $confirmation $adminSession @{} | Out-Null
        Check ((Invoke-WebRequest "$baseUrl/Warga/DenahGaleri" -WebSession $residentSession).Content -notmatch $name) 'Deleted content remains visible.'
    }
    $removedPhoto = Invoke-WebRequest "$baseUrl/Media/Foto/$photoId" -WebSession $residentSession -SkipHttpErrorCheck
    Check ($removedPhoto.StatusCode -eq 404) 'Deleted photo is still served.'
    Check (@(Get-ChildItem $env:Media__Directory -File | Where-Object Name -Match '^[a-f0-9]{32}\.(png|jpg)$').Count -eq 0) 'Deleted gallery photo left a stored image.'
    Write-Output 'PASS: Delete confirmation, CSRF validation, database deletion and stored image cleanup.'

    $registration = Invoke-WebRequest "$baseUrl/Account/Daftar" -SessionVariable otherSession
    $created = Post-Form 'Account/Daftar' $registration $otherSession @{
        Nik = '0000000000000124'; Name = 'Warga Kedua Uji'; Address = 'Alamat Uji'
        Phone = '081234567890'; BirthDate = '2000-01-01'; Email = 'warga_kedua@example.com'
        Username = 'warga_kedua_uji'; Password = $residentPassword; ConfirmPassword = $residentPassword
    }
    Check ($created.Content -match 'Pendaftaran tersimpan') 'Resident registration failed.'
    $review = Invoke-WebRequest "$baseUrl/Pengurus/VerifikasiAkun" -WebSession $adminSession
    $residentAccountId = [regex]::Match($review.Content, 'name="id" value="(\d+)"').Groups[1].Value
    Check ($residentAccountId.Length -gt 0) 'Pending resident account is missing.'
    Post-Form 'Pengurus/PutuskanAkun' $review $adminSession @{ id = $residentAccountId; keputusan = 'approved' } | Out-Null
    $residentLogin = Invoke-WebRequest "$baseUrl/Account/Login" -WebSession $otherSession
    $dashboard = Post-Form 'Account/Login' $residentLogin $otherSession @{
        Username = 'warga_kedua_uji'; Password = $residentPassword; LoginRole = 'warga'
    }
    Check ($dashboard.Content -match 'Pengumuman Integrasi Uji' -and $dashboard.Content -match '&lt;i&gt;ISI_UTUH_UJI&lt;/i&gt;') 'Resident dashboard must display the text safely.'
    $archive = Invoke-WebRequest "$baseUrl/Warga/Pengumuman" -WebSession $otherSession
    Check ($archive.Content -match 'Pengumuman Integrasi Uji') 'The full resident announcement list is missing the published entry.'

    $appointmentDate=[DateTime]::UtcNow.AddHours(7).AddDays(3).ToString('yyyy-MM-dd')
    $appointmentForm=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu" -WebSession $residentSession
    $past=Post-Form 'Warga/JanjiTemu' $appointmentForm $residentSession @{Purpose='Uji'; Date='2000-01-01'; Time='10:00'}
    Check ($past.Content -match 'Pilih jadwal setelah') 'Past appointment accepted.'
    $blank=Post-Form 'Warga/JanjiTemu' $appointmentForm $residentSession @{Purpose=' '; Date=$appointmentDate; Time='10:00'}
    Check ($blank.Content -match 'Tuliskan pertanyaan') 'Blank purpose accepted.'
    $mine=Post-Form 'Warga/JanjiTemu' $appointmentForm $residentSession @{Purpose='<b>KEPERLUAN_PERTAMA</b>'; Date=$appointmentDate; Time='10:00'; UserId=999; Status='approved'}
    Check ($mine.Content -match 'Pengajuan tersimpan' -and $mine.Content -match '&lt;b&gt;KEPERLUAN_PERTAMA&lt;/b&gt;' -and $mine.Content -match 'Menunggu') 'Submission, encoding or trusted ownership failed.'
    $duplicate=Post-Form 'Warga/JanjiTemu' $appointmentForm $residentSession @{Purpose='Duplikat'; Date=$appointmentDate; Time='10:00'}
    Check ($duplicate.Content -match 'sudah memiliki pengajuan aktif') 'Duplicate appointment accepted.'
    $otherForm=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu" -WebSession $otherSession
    Check ($otherForm.Content -notmatch 'KEPERLUAN_PERTAMA') 'Other resident can see private request.'
    $other=Post-Form 'Warga/JanjiTemu' $otherForm $otherSession @{Purpose='KEPERLUAN_KEDUA'; Date=$appointmentDate; Time='10:00'}
    Check ($other.Content -match 'Pengajuan tersimpan' -and $other.Content -notmatch 'KEPERLUAN_PERTAMA') 'Second resident submission failed.'
    $mineAgain=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu?id_user=999" -WebSession $residentSession
    Check ($mineAgain.Content -notmatch 'KEPERLUAN_KEDUA') 'Ownership filter bypassed.'
    $adminAppointments=Invoke-WebRequest "$baseUrl/Pengurus/JanjiTemu" -WebSession $adminSession
    Check ($adminAppointments.Content -match 'KEPERLUAN_PERTAMA' -and $adminAppointments.Content -match 'KEPERLUAN_KEDUA') 'Admin cannot read both requests.'
    $ids=[regex]::Matches($adminAppointments.Content,'/Pengurus/UbahJanjiTemu/(\d+)')
    Check ($ids.Count -eq 2) 'Expected two pending appointments.'
    $firstId=$ids[0].Groups[1].Value
    $secondId=$ids[1].Groups[1].Value
    $reviewForm=Invoke-WebRequest "$baseUrl/Pengurus/UbahJanjiTemu/$firstId" -WebSession $adminSession
    $approved=Post-Form 'Pengurus/UbahJanjiTemu' $reviewForm $adminSession @{Id=$firstId; Date=$appointmentDate; Time='10:00'; Status='approved'; OriginalStatus='pending'}
    Check ($approved.Content -match 'Tindak lanjut janji temu tersimpan') 'Approval failed.'
    $reviewOther=Invoke-WebRequest "$baseUrl/Pengurus/UbahJanjiTemu/$secondId" -WebSession $adminSession
    $collision=Post-Form 'Pengurus/UbahJanjiTemu' $reviewOther $adminSession @{Id=$secondId; Date=$appointmentDate; Time='10:00'; Status='approved'; OriginalStatus='pending'}
    Check ($collision.Content -match 'Jadwal berbenturan') 'Conflicting appointment approved.'
    $rescheduled=Post-Form 'Pengurus/UbahJanjiTemu' $reviewOther $adminSession @{Id=$secondId; Date=$appointmentDate; Time='11:00'; Status='approved'; OriginalStatus='pending'}
    Check ($rescheduled.Content -match 'Tindak lanjut janji temu tersimpan') 'Reschedule failed.'
    $reviewApproved=Invoke-WebRequest "$baseUrl/Pengurus/UbahJanjiTemu/$firstId" -WebSession $adminSession
    $earlyComplete=Post-Form 'Pengurus/UbahJanjiTemu' $reviewApproved $adminSession @{Id=$firstId; Date=$appointmentDate; Time='10:00'; Status='complete'; OriginalStatus='approved'}
    Check ($earlyComplete.Content -match 'belum waktunya') 'Future appointment marked complete.'
    $yesterday=[DateTime]::UtcNow.AddHours(7).AddDays(-1).ToString('yyyy-MM-dd')
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -I -d $database -Q "SET ARITHABORT ON; SET NUMERIC_ROUNDABORT OFF; UPDATE janji_temu SET tanggal='$yesterday' WHERE id_janji=$firstId" | Out-Null
    Check ($LASTEXITCODE -eq 0) 'Test fixture date update failed.'
    $completed=Post-Form 'Pengurus/UbahJanjiTemu' $reviewApproved $adminSession @{Id=$firstId; Date=$yesterday; Time='10:00'; Status='complete'; OriginalStatus='approved'}
    Check ($completed.Content -match 'Tindak lanjut janji temu tersimpan' -and $completed.Content -match 'Selesai') 'Completion failed.'
    $reviewSecond=Invoke-WebRequest "$baseUrl/Pengurus/UbahJanjiTemu/$secondId" -WebSession $adminSession
    $rejected=Post-Form 'Pengurus/UbahJanjiTemu' $reviewSecond $adminSession @{Id=$secondId; Date=$appointmentDate; Time='11:00'; Status='rejected'; OriginalStatus='approved'}
    Check ($rejected.Content -match 'Ditolak') 'Rejection failed.'
    foreach($path in @('Pengurus/JanjiTemu',"Pengurus/UbahJanjiTemu/$firstId")) {
        $blocked=Invoke-WebRequest "$baseUrl/$path" -WebSession $residentSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        Check ($blocked.StatusCode -eq 302 -and $blocked.Headers.Location -match 'AksesDitolak') 'Resident reached admin appointments.'
    }
    $withoutToken=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu" -Method Post -WebSession $residentSession -SkipHttpErrorCheck
    Check ($withoutToken.StatusCode -eq 400) 'Appointment POST lacks CSRF validation.'
    $publicAppointment=Invoke-WebRequest "$baseUrl/Warga/JanjiTemu" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($publicAppointment.StatusCode -eq 302 -and $publicAppointment.Headers.Location -match 'Login') 'Anonymous appointment access allowed.'
    Write-Output 'PASS: Appointments, owner isolation, spoofed user/status rejection, schedule conflicts, rescheduling, completion/rejection, validation, role access and CSRF.'
    $edit = Invoke-WebRequest "$baseUrl/Pengurus/UbahPengumuman/$id" -WebSession $adminSession
    $updated = Post-Form 'Pengurus/UbahPengumuman' $edit $adminSession @{
        Id = $id; Title = 'Pengumuman Integrasi Diubah'; Body = 'Isi pengumuman yang diperbarui'; PublishedOn = '2026-01-01'
    }
    Check ($updated.Content -match 'Perubahan pengumuman tersimpan') 'Admin edit failed.'
    $archive = Invoke-WebRequest "$baseUrl/Warga/Pengumuman" -WebSession $residentSession
    Check ($archive.Content -match 'Isi pengumuman yang diperbarui' -and $archive.Content -notmatch 'Pengumuman Integrasi Uji') 'The updated announcement is not visible to residents.'
    $confirm = Invoke-WebRequest "$baseUrl/Pengurus/HapusPengumuman/$id" -WebSession $adminSession
    Check ((Invoke-WebRequest "$baseUrl/Warga/Pengumuman" -WebSession $residentSession).Content -match 'Pengumuman Integrasi Diubah') 'The confirmation GET must not delete anything.'
    $withoutToken = Invoke-WebRequest "$baseUrl/Pengurus/HapusPengumuman/$id" -WebSession $adminSession -Method Post -SkipHttpErrorCheck
    Check ($withoutToken.StatusCode -eq 400) 'The delete endpoint must require CSRF validation.'
    $deleted = Post-Form "Pengurus/HapusPengumuman/$id" $confirm $adminSession @{}
    Check ($deleted.Content -match 'Pengumuman dihapus') 'Admin delete failed.'
    $archive = Invoke-WebRequest "$baseUrl/Warga/Pengumuman" -WebSession $residentSession
    Check ($archive.Content -match 'Belum ada pengumuman' -and $archive.Content -notmatch 'Pengumuman Integrasi Diubah') 'The deleted announcement is still shown to residents.'
    Write-Output 'PASS: Edit, confirmation GET, CSRF protection and delete.'
}
finally {
    if ($processForTest -and -not $processForTest.HasExited) {
        Stop-Process -Id $processForTest.Id
        $processForTest.WaitForExit(5000) | Out-Null
    }
    if ($databaseReady) {
        & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -Q "DROP DATABASE [$database]" | Out-Null
        Check ($LASTEXITCODE -eq 0) 'The isolated test database could not be removed.'
    }
    $env:Media__Directory = $previousMedia
    $env:ConnectionStrings__SiWarga = $previousConnection
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:ASPNETCORE_URLS = $previousUrls
    Pop-Location
}




