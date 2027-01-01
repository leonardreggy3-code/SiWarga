param(
    [string]$BaseUrl = 'http://localhost:5262',
    [string]$ExistingUsername
)

$ErrorActionPreference = 'Stop'

function Assert-AccountCheck([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}

$registration = Invoke-WebRequest "$BaseUrl/Account/Daftar" -SessionVariable visitor
Assert-AccountCheck ($registration.Content -match '<form[^>]+action="/Account/Daftar"') 'Daftar must post to the account controller.'
Assert-AccountCheck ($registration.Content -match 'name="__RequestVerificationToken"') 'Daftar must issue an anti-forgery token.'
Assert-AccountCheck ($registration.Content -match 'name="Email"') 'Daftar must collect the email required by users.'

$noToken = Invoke-WebRequest "$BaseUrl/Account/Daftar" -Method Post -Body @{ Nik = '123' } -SkipHttpErrorCheck
Assert-AccountCheck ($noToken.StatusCode -eq 400) 'A POST without an anti-forgery token must be rejected.'

$token = [regex]::Match($registration.Content, 'name="__RequestVerificationToken"[^>]+value="([^"]+)"').Groups[1].Value
Assert-AccountCheck ($token.Length -gt 0) 'The registration token must have a value.'
$invalid = Invoke-WebRequest "$BaseUrl/Account/Daftar" -Method Post -WebSession $visitor -Body @{
    Nik = '123'
    __RequestVerificationToken = $token
}
Assert-AccountCheck ($invalid.Content -match 'NIK harus terdiri dari 16 angka') 'An invalid NIK must be rejected by the server.'

$invalidAccount = Invoke-WebRequest "$BaseUrl/Account/Daftar" -Method Post -WebSession $visitor -Body @{
    Nik = '123'
    Username = 'asu'
    Email = 'testing@gmail.co'
    __RequestVerificationToken = $token
}
Assert-AccountCheck ($invalidAccount.Content -match 'Username mengandung kata yang tidak diizinkan') 'The registration POST must reject a disallowed username.'
Assert-AccountCheck ($invalidAccount.Content -match 'gmail\.com\?') 'The registration POST must suggest gmail.com for gmail.co.'

function Test-RegistrationField([string]$Name, [string]$Value) {
    $body = @{ __RequestVerificationToken = $token }
    $body[$Name] = $Value
    return Invoke-RestMethod "$BaseUrl/Account/CekPendaftaran" -Method Post -WebSession $visitor -Body $body
}

foreach ($name in 'AsU', 'a.s.u99', 'a5u12', 'kontol_01') {
    $result = Test-RegistrationField 'username' $name
    Assert-AccountCheck ($result.invalid -and $result.message -match 'kata yang tidak diizinkan') "Live check must reject the disallowed username variant '$name'."
}
foreach ($email in 'testing@gmail.co', 'testing@GMIAL.COM') {
    $result = Test-RegistrationField 'email' $email
    Assert-AccountCheck ($result.invalid -and $result.message -match 'gmail\.com\?') "Live check must suggest gmail.com for '$email'."
}
$result = Test-RegistrationField 'email' 'testing@domain'
Assert-AccountCheck ($result.invalid) 'An email address needs a valid domain.'
foreach ($email in 'test+siwarga@example.co', 'testing@gmail.com', 'testing@contoh.co.id') {
    $result = Test-RegistrationField 'email' $email
    Assert-AccountCheck (-not $result.invalid) "Live check must accept the syntax of '$email'."
}

if ($ExistingUsername) {
    $result = Test-RegistrationField 'username' $ExistingUsername.ToUpperInvariant()
    Assert-AccountCheck ($result.invalid -and $result.message -match 'sudah digunakan') 'An existing username must be rejected regardless of letter case.'
    $availableUsername = 'basuki_' + [Guid]::NewGuid().ToString('N')
    $result = Test-RegistrationField 'username' $availableUsername
    Assert-AccountCheck (-not $result.invalid -and $result.message -match 'tersedia') 'An unused name containing a short fragment must remain available.'
}

foreach ($route in 'Pengurus/VerifikasiAkun', 'Pengurus/DataPenduduk', 'Warga/Dashboard',
                   'Warga/Pengumuman', 'Pengurus/Pengumuman', 'Pengurus/UbahPengumuman', 'Pengurus/HapusPengumuman/1',
                   'Pengurus/DataBansos', 'Pengurus/UbahBansos', 'Pengurus/UbahPenerimaBansos', 'Warga/Bansos') {
    $response = Invoke-WebRequest "$BaseUrl/$route" -MaximumRedirection 0 -SkipHttpErrorCheck -ErrorAction SilentlyContinue
    Assert-AccountCheck ($response.StatusCode -eq 302 -and $response.Headers.Location -match '/Account/Login') "Anonymous users must be redirected to login from $route."
}

Write-Output 'Account smoke checks passed.'
