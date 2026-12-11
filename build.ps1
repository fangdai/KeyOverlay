# Biên dịch KeyOverlay.exe bằng trình biên dịch C# có sẵn trong Windows (.NET Framework 4)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Set-Location $PSScriptRoot
& $csc /nologo /target:winexe /codepage:65001 /optimize+ /out:KeyOverlay.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll KeyOverlay.cs
