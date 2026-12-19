# Yeni sürümü GitHub'a yükler. Önce Data.cs'deki VERSION artırılmış ve oyun derlenmiş olmalı.
param([Parameter(Mandatory)][string]$Repo, [Parameter(Mandatory)][string]$GameDir, [Parameter(Mandatory)][string]$Notes)
$ErrorActionPreference = 'Stop'; $here = Split-Path -Parent $MyInvocation.MyCommand.Path; $out = Join-Path ([IO.Path]::GetTempPath()) 'ma3_release'
& (Join-Path $here 'build.ps1') -Repo $Repo -GameDir $GameDir -Out $out
$ver = (Select-String (Join-Path $here '..\Assets\Scripts\Data.cs') -Pattern 'VERSION = "([\d.]+)"').Matches[0].Groups[1].Value
gh release create "v$ver" (Join-Path $out 'MysticAbyssIII.zip') (Join-Path $out 'MysticAbyssLauncher.exe') --repo $Repo --title "Mystic Abyss III $ver" --notes-file $Notes
if ($LASTEXITCODE) { throw 'Yayınlanamadı' }
