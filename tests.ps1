$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /lib:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:System.Web.Extensions.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /codepage:65001 /resource:assets\lynvolt.png,mark.png /target:exe /main:Checks /platform:x64 /out:dist\Checks.exe src\*.cs tests\Checks.cs
if ($LASTEXITCODE) {throw 'Compilation failed'}
.\dist\Checks.exe
if ($LASTEXITCODE) {throw 'Checks failed'}
