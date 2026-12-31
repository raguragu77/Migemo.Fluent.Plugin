# 配布用の zip を dist に作成する。辞書は先に build-dict.ps1 で作っておく
param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
$proj = Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\Migemo.Fluent.Plugin.csproj'
$version = ([version]([xml](Get-Content $proj -Raw)).SelectSingleNode('//Version').InnerText).ToString(3)
$dist = Join-Path $PSScriptRoot 'dist'
$stage = Join-Path $dist "Migemo.Fluent.Plugin-$version"
if (-not (Test-Path (Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\dict\dictionary.txt'))) { throw 'Run build-dict.ps1 first.' }
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }

# DebugType=none: DLL にビルドした PC のフォルダー名を残さない
& $DotNet build $proj -c Release --no-incremental -p:DebugType=none -o "$stage\plugin"
if ($LASTEXITCODE) { throw 'Build failed.' }
Copy-Item (Join-Path $PSScriptRoot 'install.ps1'), (Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'LICENSE') $stage
Compress-Archive $stage "$stage.zip" -Force
Get-FileHash "$stage.zip" -Algorithm SHA256