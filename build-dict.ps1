# 辞書の素材（約195MB）を取得し、Migemo.Fluent.Plugin\dict\dictionary.txt を作る。取得済みの素材は再利用する
param(
    [string]$DotNet = 'dotnet',
    [string]$Source = (Join-Path ([IO.Path]::GetTempPath()) 'migemo-dict-source')
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$mozc = 'https://raw.githubusercontent.com/google/mozc/83e3c2bc7dd937cdfaeefc12dffce68a1e4a58bb'
$sudachi = 'https://raw.githubusercontent.com/WorksApplications/SudachiDict/830bf9e1313f6f75235ba87ee041e144dbcad8c1'
$files = @(
    @('unidic.zip', "https://clrd.ninjal.ac.jp/unidic_archive/cwj/2.1.2/unidic-mecab-2.1.2_src.zip", '6CCE98269214CE7DE6159F61A25FFC5B436375C098CC86D6AA98C0605CBF90D4'),
    @('mozc/dictionary00.txt', "$mozc/src/data/dictionary_oss/dictionary00.txt", '5B81C3DACCDB4CD61606D61F136ED1F553DF64FFDE3F3EBCB586E389FB298F83'),
    @('mozc/dictionary01.txt', "$mozc/src/data/dictionary_oss/dictionary01.txt", '1CC98C17FB138ADACFA380074519923B3509FA6B153EB2BB71CA0889E090C80A'),
    @('mozc/dictionary02.txt', "$mozc/src/data/dictionary_oss/dictionary02.txt", '5541D559213A80DFD63C81B1E6976F20D5321342103CDB1E3B8AEB727FB4F99F'),
    @('mozc/dictionary03.txt', "$mozc/src/data/dictionary_oss/dictionary03.txt", '2F40116C3FC09EDEA0989F2856F556A34D25F1CC239B56E7243E175C30290A8F'),
    @('mozc/dictionary04.txt', "$mozc/src/data/dictionary_oss/dictionary04.txt", '1B08889C527AFC3DAD403F89452D1FC60187FED8131EB1101FFADB0ECB82BC9A'),
    @('mozc/dictionary05.txt', "$mozc/src/data/dictionary_oss/dictionary05.txt", '614B4B8246173E68D80BFAAE897DFB4990EAC3EE9C8BB2EEDC3C1F2A3D681D00'),
    @('mozc/dictionary06.txt', "$mozc/src/data/dictionary_oss/dictionary06.txt", 'F22DD6184E46E49EC302B42746626AF3D4E0ECD269B3B96316E57343AF777C34'),
    @('mozc/dictionary07.txt', "$mozc/src/data/dictionary_oss/dictionary07.txt", 'D05ECFB3D4E4AE721637DBA56FF63057255EBB8E350B0E2996796DF9323A5755'),
    @('mozc/dictionary08.txt', "$mozc/src/data/dictionary_oss/dictionary08.txt", 'B5446C22B68EFED2F8B070ABD8B127D352A74C21398E59AB40DBF5B4F8AE8906'),
    @('mozc/dictionary09.txt', "$mozc/src/data/dictionary_oss/dictionary09.txt", '1258BF824C44186917A6501884F336B7C04AAD1983E7D7E60573800EF39AA886'),
    @('mozc/single_kanji.tsv', "$mozc/src/data/single_kanji/single_kanji.tsv", 'BFA6A4BE1319A144F770BA281DFC04091A05320E334357F949B293DC5F9C3D0C'),
    @('synonyms.txt', "$sudachi/src/main/text/synonyms.txt", '0B0C80C0505015FA6BD625B5F3B1AD4F5DCD15D4CF3E5215790FF86EFE98A716')
)
New-Item -ItemType Directory -Force (Join-Path $Source 'mozc') | Out-Null
foreach ($file in $files) {
    $name, $url, $hash = $file
    $path = Join-Path $Source $name
    if (-not (Test-Path $path)) { Write-Host "Downloading $url"; Invoke-WebRequest $url -OutFile $path -UseBasicParsing }
    if ((Get-FileHash $path -Algorithm SHA256).Hash -ne $hash) { throw "SHA256 mismatch: $path" }
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $Source 'unidic.zip'))
try {
    $lex = $zip.Entries | Where-Object Name -eq 'lex.csv'
    [IO.Compression.ZipFileExtensions]::ExtractToFile($lex, (Join-Path $Source 'lex.csv'), $true)
}
finally { $zip.Dispose() }

& $DotNet run --project (Join-Path $PSScriptRoot 'Migemo.DictBuilder') -c Release -- $Source (Join-Path $PSScriptRoot 'Migemo.Fluent.Plugin\dict\dictionary.txt')
if ($LASTEXITCODE) { throw 'Dictionary build failed.' }
