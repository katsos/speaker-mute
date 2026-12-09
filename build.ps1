# Builds dist\SpeakerMute-v<Version>.exe with the C# compiler that ships with Windows.
#   .\build.ps1 -Version 1.0.0
param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version)
$ErrorActionPreference = 'Stop'

$src = Join-Path $PSScriptRoot 'src'
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null

$versionFile = Join-Path $dist 'Version.cs'
@"
[assembly: System.Reflection.AssemblyVersion("$Version.0")]
[assembly: System.Reflection.AssemblyFileVersion("$Version.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("$Version")]
"@ | Set-Content $versionFile

$exe = Join-Path $dist "SpeakerMute-v$Version.exe"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /codepage:65001 /target:winexe `
  "/win32icon:$src\icon.ico" "/win32manifest:$src\app.manifest" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:Microsoft.CSharp.dll `
  "/out:$exe" "$src\Program.cs" $versionFile
$failed = $LASTEXITCODE
Remove-Item $versionFile
if ($failed) { throw "Build failed" }
Get-Item $exe
