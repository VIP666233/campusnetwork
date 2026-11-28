$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$out=Join-Path $root '.build/monitor-tests.exe'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
$sources=@(Get-ChildItem "$root/src/*.cs" | ForEach-Object FullName)
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /utf8output /target:exe /main:MonitorTests "/out:$out" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Security.dll /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll $sources (Join-Path $PSScriptRoot 'MonitorTests.cs')
if($LASTEXITCODE -ne 0){throw 'Monitor compile failed'}
& $out
if($LASTEXITCODE -ne 0){throw 'Monitor tests failed'}