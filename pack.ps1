param([string]$Tag)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
& .\tests.ps1
& .\build.ps1
$exe=Get-Item dist\Lynvolt.exe
$version=([version]$exe.VersionInfo.FileVersion).ToString(3)
if ($Tag -and $Tag -cne "v$version") { throw "Tag $Tag does not match v$version" }
$sections=(Get-Content CHANGELOG.md -Raw -Encoding UTF8) -split '(?m)^# Lynvolt '
$section=@($sections | Where-Object { ($_ -split '\r?\n')[0].Trim() -ceq $version })
if ($section.Count -ne 1) {throw "Missing or duplicate release notes for $version"}
$notes=($section[0].Substring($version.Length)).Trim()
if (!$notes){throw 'Empty release notes'}
$notes += [Environment]::NewLine + [Environment]::NewLine + (Get-Content INSTALL.txt -Encoding UTF8 -Raw)
$notes | Set-Content -Encoding UTF8 dist\notes.md
$zip="dist\Lynvolt-$version.zip"
Compress-Archive -LiteralPath $exe.FullName,"$PSScriptRoot\INSTALL.txt","$PSScriptRoot\README.md","$PSScriptRoot\assets" -DestinationPath $zip -Force
$files=@($exe.FullName,$zip)
$files | ForEach-Object {
    (Get-FileHash $_ -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+(Split-Path $_ -Leaf)
} | Set-Content dist\SHA256SUMS.txt -Encoding ASCII
Get-Content dist\SHA256SUMS.txt
