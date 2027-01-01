# Sourced by Appointment-Smoke.ps1 inside its isolated LocalDB/HTTP fixture.
function Inventory-Sql([string]$query) {
    $result = & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -h -1 -W -d $database -Q "SET NOCOUNT ON; $query"
    Check ($LASTEXITCODE -eq 0) 'Inventory SQL assertion failed.'
    return ($result | Out-String).Trim()
}
function Inventory-Token($page) { return [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value }
function Inventory-Post([string]$path, $page, $session, [hashtable]$fields) {
    $fields['__RequestVerificationToken'] = Inventory-Token $page
    return Invoke-WebRequest "$baseUrl/$path" -Method Post -WebSession $session -Body $fields -SkipHttpErrorCheck
}
$invToday = [DateTime]::UtcNow.AddHours(7).ToString('yyyy-MM-dd')
$invTomorrow = [DateTime]::UtcNow.AddHours(7).AddDays(1).ToString('yyyy-MM-dd')
$invPast = [DateTime]::UtcNow.AddHours(7).AddDays(-1).ToString('yyyy-MM-dd')
$invEmpty = Invoke-WebRequest "$baseUrl/Warga/Inventaris" -WebSession $residentSession
Check ($invEmpty.Content -match 'Belum ada barang' -and $invEmpty.Content -notmatch 'Kursi lipat') 'Inventory has fake/seeded data or empty page fails.'
$invForm = Invoke-WebRequest "$baseUrl/Pengurus/UbahInventaris" -WebSession $adminSession
$invInvalid = Inventory-Post 'Pengurus/UbahInventaris' $invForm $adminSession @{Id=0;Name=' ';Quantity=-1;Status='broken'}
Check ((Inventory-Sql 'SELECT COUNT(*) FROM inventaris') -eq '0') 'Invalid inventory accepted.'
$invAdded = Post-Form 'Pengurus/UbahInventaris' $invForm $adminSession @{Id=0;Name='KURSI_INVENTARIS_UJI';Quantity=2;Status='available';Description='<script>INVENTORY_XSS_UJI</script>'}
Check ($invAdded.Content -match 'Data inventaris tersimpan' -and $invAdded.Content -match '&lt;script&gt;INVENTORY_XSS_UJI' -and $invAdded.Content -notmatch '<script>INVENTORY_XSS_UJI') 'Inventory save or encoding failed.'
$invItemId = Inventory-Sql "SELECT id_barang FROM inventaris WHERE nama_barang='KURSI_INVENTARIS_UJI'"
$invResident = Invoke-WebRequest "$baseUrl/Warga/Inventaris?itemId=$invItemId" -WebSession $residentSession
$invOther = Invoke-WebRequest "$baseUrl/Warga/Inventaris?itemId=$invItemId" -WebSession $otherSession
Check ($invResident.Content -match 'KURSI_INVENTARIS_UJI' -and $invResident.Content -match 'data-available="2"') 'Resident catalog does not read real stock.'
foreach($fields in @(
    @{ItemId=$invItemId;Quantity=0;BorrowDate=$invToday},
    @{ItemId=$invItemId;Quantity=3;BorrowDate=$invToday},
    @{ItemId=$invItemId;Quantity=1;BorrowDate=$invPast},
    @{ItemId=2147483647;Quantity=1;BorrowDate=$invToday},
    @{ItemId=$invItemId;Quantity=1;BorrowDate='invalid'}
)) { $null = Inventory-Post 'Warga/AjukanPeminjaman' $invResident $residentSession $fields }
Check ((Inventory-Sql 'SELECT COUNT(*) FROM peminjaman_inventaris') -eq '0') 'Invalid loan submission inserted rows.'
$invRequest = Post-Form 'Warga/AjukanPeminjaman' $invResident $residentSession @{ItemId=$invItemId;Quantity=2;BorrowDate=$invToday;ResidentId=2147483647;Status='returned';ReturnDate=$invPast}
Check ($invRequest.Content -match 'Pengajuan peminjaman tersimpan') 'Loan request failed.'
$invLoanId = Inventory-Sql 'SELECT MAX(id_peminjaman) FROM peminjaman_inventaris'
Check ((Inventory-Sql "SELECT CONCAT(id_warga,'|',status,'|',COALESCE(CONVERT(varchar,tanggal_kembali,23),'NULL')) FROM peminjaman_inventaris WHERE id_peminjaman=$invLoanId") -eq "$residentId|pending|NULL") 'Resident identity, status or return date was spoofed.'
$invDuplicate = Inventory-Post 'Warga/AjukanPeminjaman' $invResident $residentSession @{ItemId=$invItemId;Quantity=1;BorrowDate=$invToday}
Check ($invDuplicate.Content -match 'sudah memiliki pengajuan aktif' -and (Inventory-Sql 'SELECT COUNT(*) FROM peminjaman_inventaris') -eq '1') 'Duplicate loan accepted.'
$invOtherHistory = Invoke-WebRequest "$baseUrl/Warga/Inventaris" -WebSession $otherSession
Check ($invOtherHistory.Content -notmatch "data-loan-id=`"$invLoanId`"") 'Resident can see another resident history.'
$invDenied = Inventory-Post 'Warga/KonfirmasiPeminjaman' $invOther $otherSession @{id=$invLoanId;decision='cancel'}
Check ($invDenied.StatusCode -eq 404) 'Another resident can alter a loan.'
$invAdmin = Invoke-WebRequest "$baseUrl/Pengurus/Inventaris" -WebSession $adminSession
$null = Post-Form 'Warga/AjukanPeminjaman' $invOther $otherSession @{ItemId=$invItemId;Quantity=2;BorrowDate=$invToday}
$invOtherLoanId = Inventory-Sql 'SELECT MAX(id_peminjaman) FROM peminjaman_inventaris'
$invApproved = Post-Form 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoanId;decision='approve'}
Check ($invApproved.Content -match 'Tindak lanjut peminjaman tersimpan' -and $invApproved.Content -match 'data-available="0"') 'Approval did not reserve stock.'
$invReplay = Inventory-Post 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoanId;decision='reject'}
Check ($invReplay.StatusCode -eq 409) 'Stale decision overwrote active loan.'
$invOverbook = Inventory-Post 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invOtherLoanId;decision='approve'}
Check ($invOverbook.StatusCode -eq 409) 'Approval exceeded inventory stock.'
$invEdit = Invoke-WebRequest "$baseUrl/Pengurus/UbahInventaris/$invItemId" -WebSession $adminSession
$invReduce = Inventory-Post 'Pengurus/UbahInventaris' $invEdit $adminSession @{Id=$invItemId;Name='KURSI_INVENTARIS_UJI';Quantity=1;Status='available';OriginalQuantity=2;OriginalStatus='available'}
Check ($invReduce.Content -match 'Jumlah tidak boleh kurang' -and (Inventory-Sql "SELECT jumlah FROM inventaris WHERE id_barang=$invItemId") -eq '2') 'Stock reduced below outstanding loans.'
$invDeleteForm = Invoke-WebRequest "$baseUrl/Pengurus/HapusInventaris/$invItemId" -WebSession $adminSession
Check ((Inventory-Sql "SELECT COUNT(*) FROM inventaris WHERE id_barang=$invItemId") -eq '1') 'Delete confirmation GET mutated data.'
$invDelete = Inventory-Post "Pengurus/HapusInventaris/$invItemId" $invDeleteForm $adminSession @{}
Check ($invDelete.Content -match 'memiliki riwayat' -and (Inventory-Sql "SELECT COUNT(*) FROM inventaris WHERE id_barang=$invItemId") -eq '1') 'Inventory history was deleted.'
$invNoConfirm = Inventory-Post 'Warga/KonfirmasiPeminjaman' $invResident $residentSession @{id=$invLoanId;decision='return'}
Check ($invNoConfirm.StatusCode -eq 400) 'Return lacks server confirmation.'
$invReport = Post-Form 'Warga/KonfirmasiPeminjaman' $invResident $residentSession @{id=$invLoanId;decision='return';confirmed='true'}
Check ($invReport.Content -match 'Pengembalian dilaporkan' -and $invReport.Content -match 'data-available="0"') 'Resident return report incorrectly released stock.'
$invAdminNoConfirm = Inventory-Post 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoanId;decision='return'}
Check ($invAdminNoConfirm.StatusCode -eq 400) 'Admin return lacks server confirmation.'
$invReturned = Post-Form 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoanId;decision='return';confirmed='true'}
Check ($invReturned.Content -match 'stok tersedia kembali' -and $invReturned.Content -match 'data-available="2"') 'Verified return did not release stock.'
Check ((Inventory-Sql "SELECT CONCAT(status,'|',CONVERT(varchar,tanggal_kembali,23)) FROM peminjaman_inventaris WHERE id_peminjaman=$invLoanId") -eq "returned|$invToday") 'Return date not set by server.'
$invReplay = Inventory-Post 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoanId;decision='return';confirmed='true'}
Check ($invReplay.StatusCode -eq 409) 'Repeat return accepted.'
$null = Post-Form 'Warga/KonfirmasiPeminjaman' $invOther $otherSession @{id=$invOtherLoanId;decision='cancel'}
Check ((Inventory-Sql "SELECT status FROM peminjaman_inventaris WHERE id_peminjaman=$invOtherLoanId") -eq 'cancelled') 'Pending cancellation failed.'
Write-Output 'PASS: Inventory SQL persistence, empty catalog, encoded descriptions, owner history, spoof/invalid/duplicate rejection, approval stock limits, safe editing/deletion, cancellation and verified return.'

# Two HTTP approvals compete for the same two units. Only one may commit.
$null = Post-Form 'Warga/AjukanPeminjaman' $invResident $residentSession @{ItemId=$invItemId;Quantity=2;BorrowDate=$invToday}
$invRace1 = Inventory-Sql 'SELECT MAX(id_peminjaman) FROM peminjaman_inventaris'
$null = Post-Form 'Warga/AjukanPeminjaman' $invOther $otherSession @{ItemId=$invItemId;Quantity=2;BorrowDate=$invToday}
$invRace2 = Inventory-Sql 'SELECT MAX(id_peminjaman) FROM peminjaman_inventaris'
$invHandler = [System.Net.Http.HttpClientHandler]::new()
$invHandler.CookieContainer = $adminSession.Cookies
$invHandler.AllowAutoRedirect = $false
$invClient = [System.Net.Http.HttpClient]::new($invHandler)
try {
    $invTasks = @($invRace1,$invRace2) | ForEach-Object {
        $fields = [System.Collections.Generic.Dictionary[string,string]]::new()
        $fields['id'] = [string]$_; $fields['decision'] = 'approve'; $fields['__RequestVerificationToken'] = Inventory-Token $invAdmin
        $invClient.PostAsync("$baseUrl/Pengurus/TindakPeminjaman", [System.Net.Http.FormUrlEncodedContent]::new($fields))
    }
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$invTasks)
    $invCodes = @($invTasks | ForEach-Object { [int]$_.Result.StatusCode }) | Sort-Object
    Check (($invCodes -join '|') -eq '302|409') 'Concurrent approvals did not serialize safely.'
    Check ((Inventory-Sql "SELECT SUM(jumlah_pinjam) FROM peminjaman_inventaris WHERE id_barang=$invItemId AND status='active'") -eq '2') 'Concurrent approvals overbooked stock.'
    $invTasks | ForEach-Object { $_.Result.Dispose() }
} finally { $invClient.Dispose() }
$invWinner = Inventory-Sql "SELECT id_peminjaman FROM peminjaman_inventaris WHERE id_barang=$invItemId AND status='active'"
$invLoser = Inventory-Sql "SELECT id_peminjaman FROM peminjaman_inventaris WHERE id_barang=$invItemId AND status='pending'"
$null = Post-Form 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invLoser;decision='reject'}
$null = Post-Form 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invWinner;decision='return';confirmed='true'}
Check ((Inventory-Sql "SELECT status FROM peminjaman_inventaris WHERE id_peminjaman=$invLoser") -eq 'rejected') 'Admin rejection failed.'

# Future reservations remain held until their borrow date, even if a caller spoofs return fields.
$null = Post-Form 'Warga/AjukanPeminjaman' $invResident $residentSession @{ItemId=$invItemId;Quantity=1;BorrowDate=$invTomorrow}
$invFutureId = Inventory-Sql 'SELECT MAX(id_peminjaman) FROM peminjaman_inventaris'
$null = Post-Form 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invFutureId;decision='approve'}
$invFutureReturn = Inventory-Post 'Pengurus/TindakPeminjaman' $invAdmin $adminSession @{id=$invFutureId;decision='return';confirmed='true'}
Check ($invFutureReturn.StatusCode -eq 409) 'Future loan returned before borrow date.'
$invFutureReport = Inventory-Post 'Warga/KonfirmasiPeminjaman' $invResident $residentSession @{id=$invFutureId;decision='return';confirmed='true'}
Check ($invFutureReport.StatusCode -eq 409) 'Resident future loan returned before borrow date.'
$invEdit = Invoke-WebRequest "$baseUrl/Pengurus/UbahInventaris/$invItemId" -WebSession $adminSession
$null = Post-Form 'Pengurus/UbahInventaris' $invEdit $adminSession @{Id=$invItemId;Name='KURSI_INVENTARIS_UJI';Quantity=3;Status='unavailable';OriginalQuantity=2;OriginalStatus='available'}
$invStale = Inventory-Post 'Pengurus/UbahInventaris' $invEdit $adminSession @{Id=$invItemId;Name='KURSI_INVENTARIS_UJI';Quantity=4;Status='available';OriginalQuantity=2;OriginalStatus='available'}
Check ($invStale.StatusCode -eq 409) 'Stale stock edit was accepted.'
$invUnavailable = Inventory-Post 'Warga/AjukanPeminjaman' $invOther $otherSession @{ItemId=$invItemId;Quantity=1;BorrowDate=$invToday}
Check ($invUnavailable.Content -match 'Barang tidak tersedia') 'Unavailable inventory can be borrowed.'
$invSearch = Invoke-WebRequest "$baseUrl/Warga/Inventaris?search=NO_SUCH_INVENTORY" -WebSession $residentSession
Check ($invSearch.Content -match 'Belum ada barang yang cocok' -and $invSearch.Content -notmatch "data-item-id=`"$invItemId`"") 'Inventory search failed.'
$invAdd2 = Post-Form 'Pengurus/UbahInventaris' $invForm $adminSession @{Id=0;Name='BARANG_HAPUS_UJI';Quantity=0;Status='unavailable'}
$invDeleteId = Inventory-Sql "SELECT id_barang FROM inventaris WHERE nama_barang='BARANG_HAPUS_UJI'"
$invDeleteConfirm = Invoke-WebRequest "$baseUrl/Pengurus/HapusInventaris/$invDeleteId" -WebSession $adminSession
$null = Post-Form "Pengurus/HapusInventaris/$invDeleteId" $invDeleteConfirm $adminSession @{}
Check ((Inventory-Sql "SELECT COUNT(*) FROM inventaris WHERE id_barang=$invDeleteId") -eq '0') 'Unused inventory deletion failed.'

foreach($path in @('Pengurus/UbahInventaris','Pengurus/HapusInventaris','Pengurus/TindakPeminjaman','Warga/AjukanPeminjaman','Warga/KonfirmasiPeminjaman')) {
    $invSession = if($path.StartsWith('Pengurus')) { $adminSession } else { $residentSession }
    $invCsrf = Invoke-WebRequest "$baseUrl/$path" -Method Post -WebSession $invSession -SkipHttpErrorCheck
    Check ($invCsrf.StatusCode -eq 400) "CSRF missing for $path."
}
foreach($path in @('Pengurus/Inventaris','Pengurus/UbahInventaris',"Pengurus/HapusInventaris/$invItemId")) {
    $invDenied = Invoke-WebRequest "$baseUrl/$path" -WebSession $residentSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($invDenied.StatusCode -eq 302 -and $invDenied.Headers.Location -match 'AksesDitolak') "Resident accessed $path."
}
$invDenied = Invoke-WebRequest "$baseUrl/Pengurus/TindakPeminjaman" -Method Post -WebSession $residentSession -Body @{id=$invFutureId;decision='return';confirmed='true';__RequestVerificationToken=(Inventory-Token $invResident)} -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($invDenied.StatusCode -eq 302 -and $invDenied.Headers.Location -match 'AksesDitolak') 'Resident accessed admin decision POST.'
foreach($path in @('Pengurus/Inventaris','Warga/Inventaris')) {
    $invAnon = Invoke-WebRequest "$baseUrl/$path" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($invAnon.StatusCode -eq 302 -and $invAnon.Headers.Location -match 'Login') 'Anonymous inventory access allowed.'
}
Write-Output 'PASS: Concurrent stock approval, future-date guards, rejection, unavailable item/search, stale stock edit, unused deletion, role boundaries and CSRF.'
