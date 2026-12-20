$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force dist | Out-Null
$compiler="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $compiler /nologo /lib:"$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF" /r:System.Web.Extensions.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32manifest:src\Lynvolt.manifest /win32icon:assets\lynvolt.ico /resource:assets\lynvolt.png,mark.png /out:dist\Lynvolt.exe src\*.cs
if ($LASTEXITCODE) {throw 'Build failed'}
Get-FileHash dist\Lynvolt.exe
