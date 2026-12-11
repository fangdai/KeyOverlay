# Biên dịch KeyOverlay.exe bằng trình biên dịch C# có sẵn trong Windows (.NET Framework 4)
$ErrorActionPreference = "Stop"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Set-Location $PSScriptRoot
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /win32icon:KeyOverlay.ico /out:KeyOverlay.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll KeyOverlay.cs
if ($LASTEXITCODE -ne 0) { throw "Build failed (csc exit code $LASTEXITCODE)" }
