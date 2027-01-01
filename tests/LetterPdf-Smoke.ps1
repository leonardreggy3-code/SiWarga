# Sourced by Appointment-Smoke.ps1; all accounts and records are isolated fixtures.
function Pdf-CheckFile($response) {
    Check ($response.StatusCode -eq 200 -and ($response.Headers['Content-Type'] -join '') -match 'application/pdf') 'PDF MIME/status invalid.'
    Check ($response.Content -is [byte[]] -and $response.Content.Length -gt 1000) 'PDF body missing.'
    Check ([Text.Encoding]::ASCII.GetString($response.Content,0,5) -eq '%PDF-') 'Download is not a PDF.'
    Check (($response.Headers['Content-Disposition'] -join '') -match 'attachment;.*Surat-') 'PDF must download with a safe file name.'
    Check (($response.Headers['Cache-Control'] -join '') -match 'no-store') 'Private PDF can be cached.'
}
$pdfArtifactDir=Join-Path $PSScriptRoot 'artifacts'
New-Item -ItemType Directory -Path $pdfArtifactDir -Force | Out-Null
$pdfOwner=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$letterId" -WebSession $residentSession
Pdf-CheckFile $pdfOwner
[IO.File]::WriteAllBytes((Join-Path $pdfArtifactDir 'approved-letter.pdf'),$pdfOwner.Content)
$pdfAdmin=Invoke-WebRequest "$baseUrl/Pengurus/SuratPdf/$letterId" -WebSession $adminSession
$pdfSecretary=Invoke-WebRequest "$baseUrl/Pengurus/SuratPdf/$letterId" -WebSession $secretarySession
Pdf-CheckFile $pdfAdmin
Check ([Convert]::ToBase64String($pdfOwner.Content) -eq [Convert]::ToBase64String($pdfSecretary.Content)) 'Staff/owner PDFs differ.'
$pdfOther=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$letterId" -WebSession $otherSession -SkipHttpErrorCheck
Check ($pdfOther.StatusCode -eq 404) 'Another resident can download a private letter.'
foreach($route in @("Warga/SuratPdf/$letterId","Pengurus/SuratPdf/$letterId")) {
    $anonymousPdf=Invoke-WebRequest "$baseUrl/$route" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($anonymousPdf.StatusCode -eq 302 -and $anonymousPdf.Headers.Location -match 'Login') 'Anonymous PDF access allowed.'
}
foreach($blockedSession in @($staffSessions['cash_staff'],$staffSessions['technical_staff'])) {
    $blockedPdf=Invoke-WebRequest "$baseUrl/Pengurus/SuratPdf/$letterId" -WebSession $blockedSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Check ($blockedPdf.StatusCode -eq 302 -and $blockedPdf.Headers.Location -match 'AksesDitolak') 'Unrelated staff role can download letters.'
}
$rejectedPdf=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$secondLetterId" -WebSession $otherSession -SkipHttpErrorCheck
Check ($rejectedPdf.StatusCode -eq 404) 'Rejected letter has a PDF.'
Check ((Experience-Sql "SELECT COUNT(*) FROM letter_issues WHERE id_permohonan=$secondLetterId") -eq '0') 'Failed duplicate-number approval left a PDF record.'
$pdfOwnDetail=Invoke-WebRequest "$baseUrl/Warga/DetailSurat/$letterId" -WebSession $residentSession
Check ($pdfOwnDetail.Content -match "Warga/SuratPdf/$letterId") 'Approved detail lacks PDF button.'
$pdfOldBytes=[Convert]::ToBase64String($pdfOwner.Content)
$null=Experience-Sql "UPDATE warga SET nama='Nama berubah setelah surat terbit',alamat='Alamat baru setelah terbit' WHERE id_warga=(SELECT id_warga FROM permohonan_surat WHERE id_permohonan=$letterId);"
$pdfAfter=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$letterId" -WebSession $residentSession
Check ([Convert]::ToBase64String($pdfAfter.Content) -eq $pdfOldBytes) 'Issued document changed after master-data edits.'
Write-Output 'PASS: Automatic persisted PDF, owner/admin/secretary download, private headers, anonymous/unrelated-role denial and immutable issued content.'

$pdfForm=Invoke-WebRequest "$baseUrl/Warga/FormulirSurat?jenisSurat=2" -WebSession $otherSession
$pdfNew=Post-Form 'Warga/FormulirSurat' $pdfForm $otherSession @{LetterTypeId=2;Purpose='Keperluan PDF otomatis untuk usaha warga uji.'}
$pdfNewId=Experience-Sql 'SELECT MAX(id_permohonan) FROM permohonan_surat'
$pdfPending=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$pdfNewId" -WebSession $otherSession -SkipHttpErrorCheck
Check ($pdfPending.StatusCode -eq 404) 'Pending request has a PDF.'
$pdfReview=Invoke-WebRequest "$baseUrl/Pengurus/TinjauSurat/$pdfNewId" -WebSession $secretarySession
$pdfPendingIssue=Experience-Post 'Pengurus/TerbitkanPdf' $pdfReview $secretarySession @{id=$pdfNewId}
Check ($pdfPendingIssue.StatusCode -eq 409) 'Legacy issue endpoint bypassed approval.'
$pdfToken=[regex]::Match($pdfReview.Content,'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
$pdfHandler=[Net.Http.HttpClientHandler]::new()
$pdfHandler.CookieContainer=$secretarySession.Cookies
$pdfHandler.AllowAutoRedirect=$false
$pdfClient=[Net.Http.HttpClient]::new($pdfHandler)
try {
    $pdfTasks=1..2 | ForEach-Object {
        $pdfFields=[Collections.Generic.Dictionary[string,string]]::new()
        $pdfFields['Id']=[string]$pdfNewId;$pdfFields['OriginalStatus']='pending';$pdfFields['Decision']='approved';$pdfFields['__RequestVerificationToken']=$pdfToken
        $pdfClient.PostAsync("$baseUrl/Pengurus/TinjauSurat",[Net.Http.FormUrlEncodedContent]::new($pdfFields))
    }
    [Threading.Tasks.Task]::WaitAll([Threading.Tasks.Task[]]$pdfTasks)
    Check ((@($pdfTasks | ForEach-Object {[int]$_.Result.StatusCode} | Sort-Object) -join '|') -eq '302|409') 'Concurrent letter approval did not produce one success and one conflict.'
    $pdfTasks | ForEach-Object {$_.Result.Dispose()}
} finally {$pdfClient.Dispose()}
Check ((Experience-Sql "SELECT COUNT(*) FROM letter_issues WHERE id_permohonan=$pdfNewId") -eq '1') 'Concurrent approval generated duplicate documents.'
$pdfNumber=Experience-Sql "SELECT nomor_surat FROM permohonan_surat WHERE id_permohonan=$pdfNewId"
Check ($pdfNumber -match '^\d{4,}/RT02/\d{2}/\d{4}$') 'Automatic letter number is missing.'
$pdfGenerated=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$pdfNewId" -WebSession $otherSession
Pdf-CheckFile $pdfGenerated
Check (@((Experience-Feed $otherSession).items | Where-Object {$_.url -eq "/Warga/DetailSurat/$pdfNewId" -and $_.message -match 'PDF surat siap'}).Count -eq 1) 'Approval PDF notification missing or duplicated.'

$legacyForm=Invoke-WebRequest "$baseUrl/Warga/FormulirSurat?jenisSurat=3" -WebSession $otherSession
$null=Post-Form 'Warga/FormulirSurat' $legacyForm $otherSession @{LetterTypeId=3;Purpose='Permohonan lama sebelum tersedia PDF otomatis.'}
$legacyId=Experience-Sql 'SELECT MAX(id_permohonan) FROM permohonan_surat'
$null=Experience-Sql "UPDATE permohonan_surat SET status='approved' WHERE id_permohonan=$legacyId;"
$legacyPage=Invoke-WebRequest "$baseUrl/Pengurus/TinjauSurat/$legacyId" -WebSession $adminSession
Check ($legacyPage.Content -match 'Buat PDF Surat') 'Legacy approved request lacks issuance action.'
$noTokenPdf=Invoke-WebRequest "$baseUrl/Pengurus/TerbitkanPdf" -Method Post -WebSession $adminSession -Body @{id=$legacyId} -SkipHttpErrorCheck
Check ($noTokenPdf.StatusCode -eq 400) 'PDF issuance lacks CSRF protection.'
$null=Post-Form 'Pengurus/TerbitkanPdf' $legacyPage $adminSession @{id=$legacyId}
$legacyPdf=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$legacyId" -WebSession $otherSession
Pdf-CheckFile $legacyPdf
$null=Post-Form 'Pengurus/TerbitkanPdf' $legacyPage $adminSession @{id=$legacyId}
$legacyAgain=Invoke-WebRequest "$baseUrl/Warga/SuratPdf/$legacyId" -WebSession $otherSession
Check ([Convert]::ToBase64String($legacyPdf.Content) -eq [Convert]::ToBase64String($legacyAgain.Content)) 'Repeated legacy issuance replaced the stored PDF.'
Write-Output 'PASS: Pending/rejected PDF guards, automatic numbers, concurrent approval atomicity, PDF notification and idempotent legacy issuance with CSRF.'

$bootstrapPassword=[Guid]::NewGuid().ToString('N')
$bootstrapLog=Join-Path $PSScriptRoot 'superadmin-bootstrap.log'
@('pdf_superadmin','pdf_superadmin@example.com',$bootstrapPassword) | & dotnet $binary --create-superadmin *> $bootstrapLog
Check ($LASTEXITCODE -eq 0) 'Superadmin bootstrap failed.'
$bootstrapPage=Invoke-WebRequest "$baseUrl/Account/Login" -SessionVariable bootstrapSession
$bootstrapDashboard=Post-Form 'Account/Login' $bootstrapPage $bootstrapSession @{Username='pdf_superadmin';Password=$bootstrapPassword;LoginRole='admin'}
Check ($bootstrapDashboard.Content -match 'Dashboard Pengurus' -and $bootstrapDashboard.Content -match 'Superadmin') 'Superadmin cannot log in through Admin choice.'
$bootstrapTechnical=Invoke-WebRequest "$baseUrl/Account/Teknis" -WebSession $bootstrapSession
Check ($bootstrapTechnical.StatusCode -eq 200) 'Bootstrapped superadmin cannot reach technical settings.'
$bootstrapDenied=Invoke-WebRequest "$baseUrl/Pengurus/SuratPdf/$letterId" -WebSession $bootstrapSession -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
Check ($bootstrapDenied.StatusCode -eq 302 -and $bootstrapDenied.Headers.Location -match 'AksesDitolak') 'Superadmin unexpectedly acquired operational letter access.'
Check ((Experience-Sql "SELECT CONCAT(id_role,'|',status) FROM users WHERE username='pdf_superadmin'") -eq '4|approved') 'Bootstrap assigned incorrect role/status.'
Write-Output 'PASS: Interactive Superadmin bootstrap command, existing Admin login choice and server-assigned technical-only role.'
& node (Join-Path $PSScriptRoot 'letter-pdf-browser-smoke.cjs')
Check ($LASTEXITCODE -eq 0) 'PDF/Superadmin browser workflow failed.'
