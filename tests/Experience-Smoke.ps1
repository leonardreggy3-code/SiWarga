# Uses the existing isolated HTTP/database/media fixture from Appointment-Smoke.ps1.
function Experience-Sql([string]$query) {
    $value=& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -h -1 -W -d $database -Q "SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; $query"
    Check ($LASTEXITCODE -eq 0) ("Experience SQL failed: " + ($value|Out-String))
    return ($value|Out-String).Trim()
}
function Experience-Token($page) { return [regex]::Match($page.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value }
function Experience-Post($path,$page,$session,[hashtable]$fields) {
    $fields['__RequestVerificationToken']=Experience-Token $page
    return Invoke-WebRequest "$baseUrl/$path" -Method Post -WebSession $session -Body $fields -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
}
function Experience-Feed($session) { return Invoke-RestMethod "$baseUrl/Notifications/Feed" -WebSession $session }
function Experience-Read($session,$page,$ids) {
    $fields=@{}; $i=0; foreach($noticeId in $ids){$fields["ids[$i]"]=[string]$noticeId;$i++}
    $response=Experience-Post 'Notifications/Read' $page $session $fields
    Check ($response.StatusCode -eq 200) 'Read status POST failed.'
    return $response.Content | ConvertFrom-Json
}

$settings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $residentSession
Check ($settings.Content -match 'Menu akun' -and $settings.Content -match 'Pengaturan akun' -and $settings.Content -match 'Keluar \(Logout\)') 'Profile menu still contains placeholder controls.'
$profileVersion=[regex]::Match($settings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$profileEmail='warga_pengumuman@example.com'
$savedProfile=Post-Form 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email=$profileEmail;Phone='0812 3333-4444';OriginalVersion=$profileVersion;Role='Admin RT';UserId=999999}
if($savedProfile.Content -notmatch 'Pengaturan akun tersimpan'){ $savedProfile.Content | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'profile-save-response.html'); Write-Output ([regex]::Match($savedProfile.Content,'<div[^>]*validation-summary-errors.*?</div>',[System.Text.RegularExpressions.RegexOptions]::Singleline).Value) }
Check ($savedProfile.Content -match 'Pengaturan akun tersimpan' -and $savedProfile.Content -match 'Nama Tampilan Uji') 'Own profile save or header display name failed.'
Check ((Experience-Sql "SELECT no_telepon FROM warga WHERE id_warga=$residentId") -eq '081233334444') 'Own resident phone not synchronized.'
Check ((Experience-Sql "SELECT id_role FROM users WHERE username='warga_pengumuman_uji'") -eq '1') 'Profile form changed own role.'
Check ((Experience-Sql "SELECT nama FROM warga WHERE id_warga=$residentId") -eq 'Warga Pengumuman Uji') 'Display name changed master identity.'
$stale=Experience-Post 'Account/Pengaturan' $settings $residentSession @{DisplayName='Stale';Email=$profileEmail;Phone='081233334444';OriginalVersion=$profileVersion}
Check ($stale.StatusCode -eq 409) 'Stale profile edit accepted.'
$settings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $residentSession
$profileVersion=[regex]::Match($settings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$emailNoPassword=Experience-Post 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email='changed-profile@example.com';Phone='081233334444';OriginalVersion=$profileVersion}
Check ($emailNoPassword.Content -match 'kata sandi saat ini' -and (Experience-Sql "SELECT email FROM users WHERE username='warga_pengumuman_uji'") -eq $profileEmail) 'Email changed without current password.'
$duplicateEmail=Experience-Post 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email='admin_pengumuman@example.com';Phone='081233334444';CurrentPassword=$residentPassword;OriginalVersion=$profileVersion}
Check ($duplicateEmail.Content -match 'Email sudah digunakan') 'Duplicate profile email accepted.'
$photoProfile=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -Method Post -WebSession $residentSession -MaximumRedirection 10 -Form @{
    __RequestVerificationToken=(Experience-Token $settings);DisplayName='Nama Tampilan Uji';Email=$profileEmail;Phone='081233334444';OriginalVersion=$profileVersion;Photo=(Get-Item $testImage)
}
Check ($photoProfile.Content -match 'Pengaturan akun tersimpan') 'Profile photo save failed.'
$avatar=Invoke-WebRequest "$baseUrl/Account/Avatar" -WebSession $residentSession
Check ($avatar.StatusCode -eq 200 -and $avatar.RawContentLength -eq (Get-Item $testImage).Length) 'Own avatar is unreadable.'
$oldAvatar=Experience-Sql "SELECT photo_path FROM user_profiles p JOIN users u ON u.id_user=p.id_user WHERE u.username='warga_pengumuman_uji'"
$otherAvatar=Invoke-WebRequest "$baseUrl/Account/Avatar?userId=1" -WebSession $otherSession -SkipHttpErrorCheck
Check ($otherAvatar.StatusCode -eq 404) 'Avatar endpoint accepted a spoofed account ID.'
$anonymousAvatar=Invoke-WebRequest "$baseUrl/Account/Avatar" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($anonymousAvatar.StatusCode -eq 302 -and $anonymousAvatar.Headers.Location -match 'Login') 'Private avatar is public.'
$settings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $residentSession
$profileVersion=[regex]::Match($settings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$fakePhoto=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -Method Post -WebSession $residentSession -MaximumRedirection 10 -Form @{
    __RequestVerificationToken=(Experience-Token $settings);DisplayName='Nama Tampilan Uji';Email=$profileEmail;Phone='081233334444';OriginalVersion=$profileVersion;Photo=(Get-Item $badImage)
}
Check ($fakePhoto.Content -match 'Isi berkas tidak sesuai') 'Fake profile image accepted.'
$null=Post-Form 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email=$profileEmail;Phone='081233334444';RemovePhoto='true';OriginalVersion=$profileVersion}
Check (-not(Test-Path -LiteralPath (Join-Path $env:Media__Directory $oldAvatar))) 'Removed avatar file remains stored.'
$missingAvatar=Invoke-WebRequest "$baseUrl/Account/Avatar" -WebSession $residentSession -SkipHttpErrorCheck
Check ($missingAvatar.StatusCode -eq 404) 'Removed profile photo still resolves.'
$settings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $residentSession
$profileVersion=[regex]::Match($settings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$emailChanged=Post-Form 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email='changed-profile@example.com';Phone='081233334444';CurrentPassword=$residentPassword;OriginalVersion=$profileVersion}
Check ($emailChanged.Content -match 'Pengaturan akun tersimpan' -and (Experience-Sql "SELECT email FROM users WHERE username='warga_pengumuman_uji'") -eq 'changed-profile@example.com') 'Verified owner cannot change own email.'
$settings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $residentSession
$profileVersion=[regex]::Match($settings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$null=Post-Form 'Account/Pengaturan' $settings $residentSession @{DisplayName='Nama Tampilan Uji';Email=$profileEmail;Phone='081233334444';CurrentPassword=$residentPassword;OriginalVersion=$profileVersion}
$adminSettings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $adminSession
$adminVersion=[regex]::Match($adminSettings.Content,'name="OriginalVersion"[^>]*value="([^"]*)"').Groups[1].Value
$adminProfile=Post-Form 'Account/Pengaturan' $adminSettings $adminSession @{DisplayName='Ketua RT Uji';Email='admin_pengumuman@example.com';Phone='02112345678';OriginalVersion=$adminVersion}
Check ($adminProfile.Content -match 'Pengaturan akun tersimpan' -and (Experience-Sql "SELECT phone FROM user_profiles p JOIN users u ON u.id_user=p.id_user WHERE u.username='admin_pengumuman_uji'") -eq '02112345678') 'Admin without resident identity cannot save own contact profile.'
Write-Output 'PASS: Own profile/contact persistence, master identity and role protection, stale edit, email password/uniqueness checks, private avatars, invalid-image rejection and photo removal.'

$residentFeed=Experience-Feed $residentSession
$otherFeed=Experience-Feed $otherSession
$residentArchive=Invoke-WebRequest "$baseUrl/Notifications/Index" -WebSession $residentSession
$otherArchive=Invoke-WebRequest "$baseUrl/Notifications/Index" -WebSession $otherSession
Check ($residentArchive.Content -match "/Warga/DetailSurat/$letterId" -or $residentFeed.unread -gt 0) 'Own status notifications missing.'
$privateNoticeId=Experience-Sql "SELECT TOP(1) id_notification FROM app_notifications WHERE audience='resident' AND id_warga=$residentId AND module='letters' AND url='/Warga/DetailSurat/$letterId' ORDER BY id_notification DESC"
Check ($privateNoticeId -match '^\d+$') 'Own letter status did not create a notification.'
Check ($otherArchive.Content -notmatch ('name="id" value="'+$privateNoticeId+'"')) 'Other resident can see private letter notification.'
$privateNotice=@{id=$privateNoticeId}
$otherPage=Invoke-WebRequest "$baseUrl/Warga/Inventaris" -WebSession $otherSession
$null=Experience-Read $otherSession $otherPage @($privateNotice.id)
Check ((Experience-Sql "SELECT COUNT(*) FROM notification_reads r JOIN users u ON u.id_user=r.id_user WHERE u.username='warga_kedua_uji' AND r.id_notification=$($privateNotice.id)") -eq '0') 'Other user marked a private notification read.'
$archive=Invoke-WebRequest "$baseUrl/Notifications/Index" -WebSession $residentSession
$allIds=[regex]::Matches($archive.Content,'name="ids" value="(\d+)"') | ForEach-Object {$_.Groups[1].Value}
$afterRead=Experience-Read $residentSession $archive $allIds
Check ($afterRead.unread -eq 0) 'Own read state not cleared.'
$feedAgain=Experience-Feed $residentSession
Check ($feedAgain.unread -eq 0) 'Read state did not persist across requests.'
$otherBefore=(Experience-Feed $otherSession).unread
$annForm=Invoke-WebRequest "$baseUrl/Pengurus/UbahPengumuman" -WebSession $adminSession
$null=Post-Form 'Pengurus/UbahPengumuman' $annForm $adminSession @{Id=0;Title='Notifikasi Aktivitas Uji';Body='Pesan uji';PublishedOn='2026-01-01'}
$newFeed=Experience-Feed $residentSession
Check ($newFeed.unread -gt 0) 'New activity did not restore unread state.'
$staleRead=Experience-Read $residentSession $archive $allIds
Check ($staleRead.unread -gt 0) 'Reading an old snapshot swallowed a new notification.'
Check ((Experience-Feed $otherSession).unread -gt $otherBefore) 'Broadcast announcement is missing from other resident.'
$noToken=Invoke-WebRequest "$baseUrl/Notifications/Read" -Method Post -WebSession $residentSession -SkipHttpErrorCheck
Check ($noToken.StatusCode -eq 400) 'Notification read status lacks CSRF protection.'
$noProfileToken=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -Method Post -WebSession $residentSession -SkipHttpErrorCheck
Check ($noProfileToken.StatusCode -eq 400) 'Profile update lacks CSRF protection.'
Write-Output 'PASS: Private and broadcast notifications, per-user persisted read state, unauthorized read isolation, stale snapshot race, new activity unread state and CSRF.'

$staffSessions=@{}
foreach($staffCase in @(@('inventory_staff',5,'Inventaris'),@('cash_staff',3,'BukuKas'),@('secretary_staff',6,'PelayananSurat'),@('technical_staff',4,'technical'))){
    $staffUsername=$staffCase[0];$staffRole=$staffCase[1]
    $null=Experience-Sql "INSERT INTO users(id_role,username,email,password,status) SELECT $staffRole,'$staffUsername','$staffUsername@example.com',password,'approved' FROM users WHERE username='admin_pengumuman_uji';"
    $staffLogin=Invoke-WebRequest "$baseUrl/Account/Login" -SessionVariable staffSession
    $staffDashboard=Post-Form 'Account/Login' $staffLogin $staffSession @{Username=$staffUsername;Password=$adminPassword;LoginRole='admin'}
    Check ($staffDashboard.Content -match 'Dashboard Pengurus') "Staff login failed for $staffUsername."
    $staffSessions[$staffUsername]=$staffSession
}
$routeModules=@{VerifikasiAkun='accounts';DataPenduduk='residents';PelayananSurat='letters';JanjiTemu='appointments';DataBansos='aid';Pengumuman='announcements';Dokumentasi='gallery';DenahRt='map';Inventaris='inventory';BukuKas='cash'}
foreach($staffUsername in $staffSessions.Keys){
    $staffSession=$staffSessions[$staffUsername]
    $allowedModules=switch($staffUsername){'inventory_staff'{@('inventory')};'cash_staff'{@('cash')};'secretary_staff'{@('accounts','residents','letters','appointments','aid','announcements','gallery','map')};default{@('technical')}}
    foreach($route in $routeModules.Keys){
        $result=Invoke-WebRequest "$baseUrl/Pengurus/$route" -WebSession $staffSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
        if($allowedModules -contains $routeModules[$route]){Check ($result.StatusCode -eq 200) "$staffUsername denied its own module $route."}
        else{Check ($result.StatusCode -eq 302 -and $result.Headers.Location -match 'AksesDitolak') "$staffUsername accessed unauthorized module $route."}
    }
    $feed=Experience-Feed $staffSession
    foreach($notice in $feed.items){
        $module=Experience-Sql "SELECT module FROM app_notifications WHERE id_notification=$($notice.id)"
        Check ($allowedModules -contains $module) "$staffUsername notification leaks another module."
    }
    $staffProfile=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $staffSession
    Check ($staffProfile.StatusCode -eq 200) 'Staff cannot open own account settings.'
    $technical=Invoke-WebRequest "$baseUrl/Account/Teknis" -WebSession $staffSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    if($staffUsername -eq 'technical_staff'){Check ($technical.StatusCode -eq 200) 'Superadmin cannot open technical settings.'}
    else {Check ($technical.StatusCode -eq 302 -and $technical.Headers.Location -match 'AksesDitolak') 'Other staff accessed technical settings.'}
}
$treasurerSession=$staffSessions['cash_staff']
$treasurerForm=Invoke-WebRequest "$baseUrl/Pengurus/TambahTransaksiKas" -WebSession $treasurerSession
$cashSaved=Post-Form 'Pengurus/TambahTransaksiKas' $treasurerForm $treasurerSession @{Kind='income';Category='Iuran uji bendahara';Amount='1000';Date='2026-01-01';Confirmed='true'}
Check ($cashSaved.Content -match 'Transaksi kas terverifikasi tersimpan') 'Treasurer cannot save its authorized cash transaction.'
Check (@((Experience-Feed $treasurerSession).items | Where-Object {$_.url -eq '/Pengurus/BukuKas'}).Count -gt 0) 'Treasurer did not receive cash-module notifications.'
$secretarySession=$staffSessions['secretary_staff']
$secretaryForm=Invoke-WebRequest "$baseUrl/Pengurus/UbahPengumuman" -WebSession $secretarySession
$secretarySaved=Post-Form 'Pengurus/UbahPengumuman' $secretaryForm $secretarySession @{Id=0;Title='Pengumuman Sekretaris Uji';Body='Pesan sekretaris uji';PublishedOn='2026-01-01'}
Check ($secretarySaved.Content -match 'Pengumuman diterbitkan') 'Secretary cannot publish an authorized announcement.'
$inventorySession=$staffSessions['inventory_staff']
$inventoryForm=Invoke-WebRequest "$baseUrl/Pengurus/UbahInventaris" -WebSession $inventorySession
$inventorySaved=Post-Form 'Pengurus/UbahInventaris' $inventoryForm $inventorySession @{Id=0;Name='Barang Pengurus Inventaris Uji';Quantity=1;Status='available'}
Check ($inventorySaved.Content -match 'Data inventaris tersimpan') 'Inventory staff cannot manage its authorized inventory.'
$inventorySettings=Invoke-WebRequest "$baseUrl/Account/Pengaturan" -WebSession $inventorySession
$blockedStaffPost=Experience-Post 'Pengurus/TinjauSurat' $inventorySettings $inventorySession @{Id=$letterId;OriginalStatus='pending';Decision='approved'}
Check ($blockedStaffPost.StatusCode -eq 403 -or ($blockedStaffPost.StatusCode -eq 302 -and $blockedStaffPost.Headers.Location -match 'AksesDitolak')) 'Inventory staff changed a letter decision through POST.'
if($blockedStaffPost.StatusCode -eq 302){
    $deniedDestination=Invoke-WebRequest $blockedStaffPost.Headers.Location[0] -WebSession $inventorySession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($deniedDestination.StatusCode -eq 403) ("Access-denied destination is not final: " + $deniedDestination.StatusCode + ' ' + $deniedDestination.Headers.Location)
}
$null=Experience-Sql "UPDATE users SET id_role=3 WHERE username='inventory_staff';"
$changedRole=Invoke-WebRequest "$baseUrl/Pengurus/Inventaris" -WebSession $inventorySession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($changedRole.StatusCode -eq 302 -and $changedRole.Headers.Location -match 'AksesDitolak') 'Changed role retained stale session access.'
$newRoleCash=Invoke-WebRequest "$baseUrl/Pengurus/BukuKas" -WebSession $inventorySession
Check ($newRoleCash.StatusCode -eq 200) 'Updated role was not applied to existing session.'
$null=Experience-Sql "UPDATE users SET status='rejected' WHERE username='inventory_staff';"
$revoked=Invoke-WebRequest "$baseUrl/Notifications/Feed" -WebSession $inventorySession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($revoked.StatusCode -eq 302 -and $revoked.Headers.Location -match 'Login') 'Disabled account retained authenticated access.'
Write-Output 'PASS: Four staff-role logins, module GET/POST boundaries, notification filtering, own settings, immediate role refresh and session revocation.'

# Supply only isolated fixture credentials for browser interaction checks.
$browserFixture=@{baseUrl=$baseUrl;adminPassword=$adminPassword;residentPassword=$residentPassword;image=$testImage;database=$database}
$browserFixture | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'experience-browser-fixture.json')
& node (Join-Path $PSScriptRoot 'experience-browser-smoke.cjs')
Check ($LASTEXITCODE -eq 0) 'Experience browser checks failed.'
