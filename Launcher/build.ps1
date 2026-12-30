# Launcher'ı derler, oyunu zip'ler. Yayınlamaz (bkz. publish.ps1).
param([Parameter(Mandatory)][string]$Repo, [Parameter(Mandatory)][string]$GameDir, [Parameter(Mandatory)][string]$Out, [switch]$SkipZip)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path; $res = Join-Path $here '..\Assets\Resources'
New-Item -ItemType Directory -Force $Out | Out-Null
$src = Join-Path $Out 'Launcher.g.cs'
[IO.File]::WriteAllText($src, [IO.File]::ReadAllText((Join-Path $here 'Launcher.cs')).Replace('@REPO@', $Repo), (New-Object Text.UTF8Encoding $true))
$font = (Get-ChildItem (Join-Path $res 'Fonts') -Filter 'Cinzel*.ttf' | Select-Object -First 1).FullName
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"; $exe = Join-Path $Out 'MysticAbyssLauncher.exe'
& $csc /nologo /target:winexe /optimize+ "/out:$exe" "/win32icon:$(Join-Path $here 'icon.ico')" "/resource:$(Join-Path $res 'UI\menu.png'),menu.png" "/resource:$font,title.ttf" /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
if ($LASTEXITCODE) { throw 'Launcher derlenemedi' }
Remove-Item $src
if (-not $SkipZip) {
    $ver = (Select-String (Join-Path $here '..\Assets\Scripts\Data.cs') -Pattern 'VERSION = "([\d.]+)"').Matches[0].Groups[1].Value
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = Join-Path $Out 'MysticAbyssIII.zip'; if (Test-Path $zip) { Remove-Item $zip }
    $root = (Resolve-Path $GameDir).Path; $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
    Get-ChildItem $root -Recurse -File | Where-Object { $_.FullName -notmatch 'DontShip|DoNotShip' -and $_.Name -ne 'version.txt' } | ForEach-Object { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $_.FullName.Substring($root.Length + 1).Replace('\', '/'), 'Optimal') }
    # MIT ve OFL, lisans metinlerinin oyunla birlikte dagitilmasini istiyor
    @(Get-Item (Join-Path $here '..\LICENSE')) + @(Get-ChildItem (Join-Path $here '..\Assets\ThirdParty\Licenses') -Filter *.txt) | ForEach-Object { $ad = if ($_.Extension) { $_.Name } else { $_.Name + '.txt' }; [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, "Lisanslar/$ad", 'Optimal') }
    $z.Dispose(); "surum $ver, zip $([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB"
}
"launcher $([math]::Round((Get-Item $exe).Length / 1KB)) KB"
