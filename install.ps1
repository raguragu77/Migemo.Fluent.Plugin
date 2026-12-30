# Fluent Search を終了し、ビルド済みのプラグインを入れて起動し直す
$ErrorActionPreference = 'Stop'
$exe = 'C:\Program Files\Fluent Search\FluentSearch.exe'
$src = Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\bin\Release\net11.0'
$root = Join-Path $env:APPDATA 'Blast'
$dst = Join-Path $root 'FluentSearchPlugins\Migemo1.0.0.0'
if (-not (Test-Path "$src\Migemo.Fluent.Plugin.dll")) { throw 'Build output not found.' }

# 設定を退避する（検索履歴を含むため、OneDrive で同期されない場所に置く）
$backup = Join-Path $HOME ('FluentSearch-settings-backup\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Force $backup | Out-Null
Copy-Item "$root\Settings\*" $backup -Recurse

# インデックスサービス（別セッション）は止めず、この画面の Fluent Search だけを終了する
$session = (Get-Process -Id $PID).SessionId
$running = @(Get-Process FluentSearch -ErrorAction SilentlyContinue | Where-Object SessionId -eq $session)
if ($running) { $running | Stop-Process -Force; $running | Wait-Process -Timeout 15 -ErrorAction SilentlyContinue }

try {
    New-Item -ItemType Directory -Force $dst | Out-Null
    # 終了直後は DLL が解放されていないことがあるため、待って再試行する
    for ($i = 1; ; $i++) {
        try { Copy-Item "$src\*" $dst -Recurse -Force; break }
        catch { if ($i -ge 20) { throw }; Start-Sleep -Milliseconds 500 }
    }
    Write-Host "INSTALLED $dst (try $i)"
}
finally {
    # コピーに失敗しても Fluent Search は起動し直す
    Start-Process explorer.exe "`"$exe`""
}