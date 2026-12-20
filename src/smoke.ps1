# SPDX-License-Identifier: GPL-3.0-only
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$PSScriptRoot\build.ps1"
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$fx\csc.exe" /nologo /codepage:65001 /out:Smoke.exe /r:Rixu.exe "/r:$fx\System.Xaml.dll" "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" Smoke.cs.test
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
$p=Start-Process -FilePath "$PSScriptRoot\Smoke.exe" -WindowStyle Hidden -PassThru
if(-not $p.WaitForExit(22000)){throw "Smoke test timed out, PID $($p.Id)"}
Get-Content -LiteralPath "$PSScriptRoot\smoke.log" -Encoding UTF8
if($p.HasExited -and $p.ExitCode -ne 0){throw 'Smoke test failed'}
