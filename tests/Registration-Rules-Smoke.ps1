# Invoked inside Appointment-Smoke.ps1's isolated LocalDB fixture, after module checks.
function Registration-Sql([string]$query) {
    $output=& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -h -1 -W -d $database -Q "SET NOCOUNT ON; SET QUOTED_IDENTIFIER ON; SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON; SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET NUMERIC_ROUNDABORT OFF; $query"
    Check ($LASTEXITCODE -eq 0) ("Registration assertion SQL failed: " + ($output | Out-String))
    return ($output | Out-String).Trim()
}
$script:registrationRuleCounter=0
function Registration-Fields([hashtable]$changes) {
    $script:registrationRuleCounter++
    $number=$script:registrationRuleCounter
    $fields=@{Nik=('111100000000'+$number.ToString('0000'));Name='Warga Uji Aturan';Address='Alamat uji';Phone='081234567890';BirthDate='2000-01-01';Email="aturan_$number@example.com";Username="aturan_$number";Password='Abcd1234';ConfirmPassword='Abcd1234'}
    foreach($key in $changes.Keys){$fields[$key]=$changes[$key]}
    return $fields
}
$rulesPage=Invoke-WebRequest "$baseUrl/Account/Daftar" -SessionVariable rulesSession
Check ($rulesPage.Content -match 'minlength="8"' -and $rulesPage.Content -match 'Minimal 8 karakter' -and $rulesPage.Content -notmatch 'minlength="12"') 'Registration still shows the old password minimum.'
foreach($override in @(
    @{Password='Abcd123';ConfirmPassword='Abcd123'},
    @{Password=('x'*129);ConfirmPassword=('x'*129)},
    @{Password='Abcd1234';ConfirmPassword='Berbeda8'},
    @{Nik='123456789012345'},
    @{Nik='12345678901234567'},
    @{Nik='123456789012345a'},
    @{Phone='1234567'},
    @{Phone='123456789012345'},
    @{Phone='0812abc456789'},
    @{Phone='0812+34567890'}
)){
    $before=Registration-Sql 'SELECT COUNT(*) FROM users'
    $invalidFields=Registration-Fields $override
    $invalidResult=Post-Form 'Account/Daftar' $rulesPage $rulesSession $invalidFields
    Check ($invalidResult.Content -notmatch 'Pendaftaran tersimpan' -and (Registration-Sql 'SELECT COUNT(*) FROM users') -eq $before) 'Invalid password, NIK or phone was accepted by the server.'
}
foreach($phoneCase in @(
    @('12345678','12345678'),
    @('12345678901234','12345678901234'),
    @('+12345678901234','+12345678901234'),
    @('0812 3456-7890','081234567890'),
    @('+62 (812) 3456-7890','+6281234567890')
)){
    $acceptedFields=Registration-Fields @{Phone=$phoneCase[0]}
    $acceptedResult=Post-Form 'Account/Daftar' $rulesPage $rulesSession $acceptedFields
    Check ($acceptedResult.Content -match 'Pendaftaran tersimpan') 'Valid eight-character password, 16-digit NIK and phone were not accepted.'
    $storedPhone=Registration-Sql "SELECT no_telepon FROM warga WHERE nik='$($acceptedFields.Nik)'"
    Check ($storedPhone -eq $phoneCase[1]) 'Phone was not normalized before saving.'
}

# A pre-recorded RT resident is reused without an automatic name/date match or data overwrite.
$masterNik='9999000011112222'
$null=Registration-Sql "INSERT INTO warga(nik,nama,alamat,no_telepon,tanggal_lahir,status_warga) VALUES('$masterNik','Nama Catatan RT','Alamat Catatan RT','081211112222','1970-02-03','active');"
$residentCount=Registration-Sql 'SELECT COUNT(*) FROM warga'
$reuseFields=Registration-Fields @{Nik=$masterNik;Name='Nama Berbeda Saat Mendaftar';BirthDate='2000-01-01'}
$reuseResult=Post-Form 'Account/Daftar' $rulesPage $rulesSession $reuseFields
Check ($reuseResult.Content -match 'Pendaftaran tersimpan' -and $reuseResult.Content -match 'data warga tetap mengikuti catatan RT') 'Existing RT NIK was blocked by automatic identity matching.'
Check ((Registration-Sql 'SELECT COUNT(*) FROM warga') -eq $residentCount) 'Existing NIK created a duplicate resident.'
Check ((Registration-Sql "SELECT CONCAT(nama,'|',alamat,'|',CONVERT(varchar,tanggal_lahir,23),'|',no_telepon) FROM warga WHERE nik='$masterNik'") -eq 'Nama Catatan RT|Alamat Catatan RT|1970-02-03|081211112222') 'Public registration changed existing master identity data.'
$rulesLogin=Invoke-WebRequest "$baseUrl/Account/Login" -SessionVariable rulesLoginSession
$pendingLogin=Post-Form 'Account/Login' $rulesLogin $rulesLoginSession @{Username=$reuseFields.Username;Password='Abcd1234';LoginRole='warga'}
Check ($pendingLogin.Content -match 'menunggu verifikasi') 'Eight-character password failed authentication or registration auto-approved itself.'
$before=Registration-Sql 'SELECT COUNT(*) FROM users'
$duplicateFields=Registration-Fields @{Nik=$masterNik}
$duplicateResult=Post-Form 'Account/Daftar' $rulesPage $rulesSession $duplicateFields
Check ($duplicateResult.Content -match 'NIK sudah digunakan oleh akun' -and (Registration-Sql 'SELECT COUNT(*) FROM users') -eq $before) 'Duplicate NIK account was accepted or returned a vague error.'
$null=Registration-Sql "UPDATE users SET status='rejected' WHERE username='$($reuseFields.Username)';"
$retryFields=Registration-Fields @{Nik=$masterNik}
$retryResult=Post-Form 'Account/Daftar' $rulesPage $rulesSession $retryFields
Check ($retryResult.Content -match 'Pendaftaran tersimpan' -and (Registration-Sql 'SELECT COUNT(*) FROM warga') -eq $residentCount) 'Rejected resident registration cannot be retried safely.'
Write-Output 'PASS: Password 8/7/129 and confirmation boundaries, NIK exactly 16 digits, telephone 8/14-digit limits and format normalization, existing RT NIK without automatic name/date matching, master-data preservation, pending login and duplicate/rejected account handling.'
