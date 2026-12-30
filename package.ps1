# 配布用の zip を dist に作成する。C/Migemo は含めず、install.ps1 が公式の配布元から取得する
param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
$proj = Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\Migemo.Fluent.Plugin.csproj'
$version = ([version]([xml](Get-Content $proj -Raw)).SelectSingleNode('//Version').InnerText).ToString(3)
$dist = Join-Path $PSScriptRoot 'dist'
$stage = Join-Path $dist "Migemo.Fluent.Plugin-$version"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }

# DebugType=none: DLL にビルドした PC のフォルダー名を残さない
& $DotNet build $proj -c Release --no-incremental -p:DebugType=none -o "$stage\plugin"
if ($LASTEXITCODE) { throw 'Build failed.' }
Remove-Item "$stage\plugin\migemo" -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item (Join-Path $PSScriptRoot 'install.ps1'), (Join-Path $PSScriptRoot 'README.md') $stage
Compress-Archive $stage "$stage.zip" -Force
Get-FileHash "$stage.zip" -Algorithm SHA256