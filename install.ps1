# Fluent Search を終了し、ビルド済みのプラグインを入れて起動し直す
$ErrorActionPreference = 'Stop'
$exe = 'C:\Program Files\Fluent Search\FluentSearch.exe'
$src = Join-Path $PSScriptRoot 'plugin' # 配布版
if (-not (Test-Path $src)) { $src = Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\bin\Release\net11.0' } # ソースからビルドした場合
$root = Join-Path $env:APPDATA 'Blast'
$dst = Join-Path $root 'FluentSearchPlugins\Migemo'
if (-not (Test-Path "$src\Migemo.Fluent.Plugin.dll")) { throw 'Build output not found.' }
if (-not (Test-Path $exe)) { throw "Fluent Search not found: $exe" }

# C/Migemo は同梱していないため、なければ公式の配布元から取得する
if (-not (Test-Path "$src\migemo\migemo.dll") -or -not (Test-Path "$src\migemo\dict\migemo-dict")) {
    $name = 'cmigemo-1.8.0-windows-msvc-amd64'
    $url = "https://github.com/koron/cmigemo/releases/download/v1.8.0/$name.zip"
    $work = Join-Path ([IO.Path]::GetTempPath()) ('migemo-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $work | Out-Null
    try {
        Write-Host "Downloading $url"
        $ProgressPreference = 'SilentlyContinue'
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest $url -OutFile "$work\migemo.zip" -UseBasicParsing
        if ((Get-FileHash "$work\migemo.zip" -Algorithm SHA256).Hash -ne '9147445CDFF8C15F8CD06126B1AFB1FBECEFC55C4A5CCBA9A3D0D1C5F9D15AD1') { throw 'C/Migemo: SHA256 mismatch.' }
        Expand-Archive "$work\migemo.zip" $work
        New-Item -ItemType Directory -Force "$src\migemo\dict" | Out-Null
        Copy-Item "$work\$name\bin\migemo.dll" "$src\migemo"
        Copy-Item "$work\$name\share\cmigemo\utf-8\*" "$src\migemo\dict" -Exclude 'migemo-dict-zh'
    }
    finally { Remove-Item $work -Recurse -Force }
}

# 設定を退避する（検索履歴を含むため、OneDrive で同期されない場所に置く）
$backup = Join-Path $HOME ('FluentSearch-settings-backup\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Force $backup | Out-Null
if (Test-Path "$root\Settings") { Copy-Item "$root\Settings\*" $backup -Recurse }

# インデックスサービス（別セッション）は止めず、この画面の Fluent Search だけを終了する
$session = (Get-Process -Id $PID).SessionId
$running = @(Get-Process FluentSearch -ErrorAction SilentlyContinue | Where-Object SessionId -eq $session)
if ($running) { $running | Stop-Process -Force; $running | Wait-Process -Timeout 15 -ErrorAction SilentlyContinue }

try {
    New-Item -ItemType Directory -Force $dst | Out-Null
    # 終了直後は DLL が解放されていないことがあるため、待って再試行する
    for ($i = 1; ; $i++) {
        try {
            Copy-Item "$src\*" $dst -Recurse -Force
            # 1.0.1 以前はフォルダー名にバージョンが付いていた。残すと二重に読み込まれるため削除する
            Get-ChildItem (Split-Path $dst) -Directory |
                Where-Object { $_.Name -match '^Migemo\d+(\.\d+)+$' -and (Test-Path "$($_.FullName)\Migemo.Fluent.Plugin.dll") } |
                ForEach-Object { Remove-Item $_.FullName -Recurse -Force; Write-Host "REMOVED $($_.FullName)" }
            break
        }
        catch { if ($i -ge 20) { throw }; Start-Sleep -Milliseconds 500 }
    }
    Get-ChildItem $dst -Recurse -File | Unblock-File
    Write-Host "INSTALLED $dst (try $i)"
}
finally {
    # コピーに失敗しても Fluent Search は起動し直す
    Start-Process explorer.exe "`"$exe`""
}