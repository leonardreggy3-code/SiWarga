$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$taskAssets=Join-Path $taskRoot 'SiWarga\ClientAssets'
$taskOutput=Join-Path $taskRoot 'SiWarga\wwwroot\js\site.js'
$taskParts=@('gsap.min.js','site-interactions.js','motion.js') | ForEach-Object {
    $taskText=[IO.File]::ReadAllText((Join-Path $taskAssets $_))
    # Source maps are not included in the local production bundle.
    $taskText=[regex]::Replace($taskText,'(?m)^//# sourceMappingURL=.*(?:\r?\n|$)','')
    "/* Source: ClientAssets/$_ */`n"+$taskText
}
New-Item -ItemType Directory -Path (Split-Path $taskOutput) -Force | Out-Null
[IO.File]::WriteAllText($taskOutput, ($taskParts -join "`n;`n"), [Text.UTF8Encoding]::new($false))
Write-Output "Bundled GSAP core, existing interactions and short entrances: $((Get-Item -LiteralPath $taskOutput).Length) bytes."
