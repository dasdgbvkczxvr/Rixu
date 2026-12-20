# SPDX-License-Identifier: GPL-3.0-only
param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$csRoot=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if(-not (Test-Path -LiteralPath "$csRoot\csc.exe")){$csRoot=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'}
Add-Type -AssemblyName System.Drawing
$ico=Join-Path $PSScriptRoot 'Rixu.ico'
$bits=[System.Drawing.Bitmap]::new(128,128)
$graphic=[System.Drawing.Graphics]::FromImage($bits)
$graphic.SmoothingMode='AntiAlias'
$bg=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(54,103,220))
$shape=[System.Drawing.Drawing2D.GraphicsPath]::new()
$shape.AddArc(4,4,58,58,180,90)
$shape.AddArc(66,4,58,58,270,90)
$shape.AddArc(66,66,58,58,0,90)
$shape.AddArc(4,66,58,58,90,90)
$shape.CloseFigure()
$graphic.FillPath($bg,$shape)
$tick=[System.Drawing.Pen]::new([System.Drawing.Color]::White,13)
$tick.StartCap='Round'
$tick.EndCap='Round'
$tick.LineJoin='Round'
$graphic.DrawLines($tick,[System.Drawing.Point[]]@([System.Drawing.Point]::new(34,64),[System.Drawing.Point]::new(55,85),[System.Drawing.Point]::new(95,42)))
$buf=[IO.MemoryStream]::new()
$bits.Save($buf,[System.Drawing.Imaging.ImageFormat]::Png)
$out=[IO.BinaryWriter]::new([IO.File]::Create($ico))
$out.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
$out.Write([int]$buf.Length)
$out.Write([int]22)
$out.Write($buf.ToArray())
$out.Dispose()
$buf.Dispose()
$graphic.Dispose()
$bits.Dispose()
$tick.Dispose()
$shape.Dispose()
$bg.Dispose()
$flags=@('/nologo','/codepage:65001','/optimize+','/target:winexe','/platform:anycpu','/win32icon:Rixu.ico',
    '/r:System.Drawing.dll','/r:System.Xml.dll','/r:System.Windows.Forms.dll',"/r:$csRoot\System.Xaml.dll",
    "/r:$csRoot\WPF\WindowsBase.dll","/r:$csRoot\WPF\PresentationCore.dll","/r:$csRoot\WPF\PresentationFramework.dll")
if($Test){$flags+=@('/define:QA','/out:Test.exe')}else{$flags+='/out:Rixu.exe'}
& "$csRoot\csc.exe" @flags *.cs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
if($Test){
    $p=Start-Process -FilePath "$PSScriptRoot\Test.exe" -Wait -WindowStyle Hidden -PassThru
    Get-Content -LiteralPath "$PSScriptRoot\checks.log" -Encoding UTF8
    if($p.ExitCode -ne 0){throw 'Checks failed'}
}

