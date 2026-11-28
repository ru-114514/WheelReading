# 配布用 zip を作る。ふだんは、フォルダの一番上にある release.bat をダブルクリックして使う。
#
#   試し    : いまのコミットから zip を作るだけ。版もタグも変えない。
#   公開    : 版を決めてコミットし、zip を作って確かめ、タグを付ける。GitHub に送ると、Releases ができる。
#             手元にできる zip（-check）は確かめ用。配るのは Releases の zip（SHA-256 もそちらに合わせてある）。
#
# zip は、コミットを一時フォルダに取り出して作る。作業中のファイルや、自分の設定（dist\settings.json・dist\profiles）は入らない。
# 出来上がりは release\ に置く（git の管理外）。
#
# 画面を使わずに動かすとき（例）:
#   powershell -ExecutionPolicy Bypass -File tools\release.ps1 -Mode test
#   powershell -ExecutionPolicy Bypass -File tools\release.ps1 -Mode publish -Version 1.0.1 -Push
param(
    [ValidateSet('', 'test', 'publish')][string]$Mode = '',
    [string]$Version = '',
    [switch]$Push
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$utf8 = New-Object System.Text.UTF8Encoding($false)
$asmPath = Join-Path $root 'src\AssemblyInfo.cs'
$logPath = Join-Path $root 'CHANGELOG.md'

function Stop-Release([string]$msg) { Write-Host ''; Write-Host $msg -ForegroundColor Red; exit 1 }
function Invoke-Git { & git @args; if ($LASTEXITCODE -ne 0) { throw "git $($args -join ' ') に失敗しました。" } }
function Get-AppVersion { if ((Get-Content $asmPath -Raw -Encoding UTF8) -match 'AssemblyInformationalVersion\("([^"]+)"\)') { $Matches[1] } else { throw 'src\AssemblyInfo.cs に版がありません。' } }
function Test-Tag([string]$tag) {
    $ErrorActionPreference = 'Continue'   # PowerShell 5 では、エラー出力を捨てるだけで止まることがあるため
    & git rev-parse -q --verify "refs/tags/$tag" *> $null
    if ($LASTEXITCODE -eq 0) { return $true }
    return [bool](& git ls-remote --tags origin "refs/tags/$tag" 2> $null)
}

# コミットを一時フォルダに取り出して、ビルドとテストをし、zip と SHA-256 を release\ に作る
function New-Package([string]$commit, [string]$name) {
    $work = Join-Path $env:TEMP "WheelReading_build_$($commit.Substring(0, 12))"
    if (Test-Path $work) { Remove-Item $work -Recurse -Force }
    try {
        Write-Host "コミット $($commit.Substring(0, 7)) を一時フォルダに取り出しています..."
        Invoke-Git clone -q --no-hardlinks $root $work
        Invoke-Git -C $work checkout -q --detach $commit
        Write-Host 'ビルドとテストをしています...'
        & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $work 'build.ps1') -Test
        if ($LASTEXITCODE -ne 0) { throw 'ビルドかテストに失敗しました。' }
        $out = Join-Path $root 'release'
        New-Item -ItemType Directory -Force $out | Out-Null
        $zip = Join-Path $out "$name.zip"
        Remove-Item $zip, "$zip.sha256" -ErrorAction SilentlyContinue
        Compress-Archive -Path (Join-Path $work 'dist\*') -DestinationPath $zip
        $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        [IO.File]::WriteAllText("$zip.sha256", "$hash  $name.zip`n", $utf8)
        Write-Host ''
        Write-Host "できました: release\$name.zip" -ForegroundColor Green
        Write-Host '中身:'
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $z = [IO.Compression.ZipFile]::OpenRead($zip)
        try { $z.Entries | ForEach-Object { Write-Host ("  {0}  ({1:N0} バイト)" -f $_.FullName, $_.Length) } } finally { $z.Dispose() }
        Write-Host "SHA-256: $hash"
    }
    finally { if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue } }
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Stop-Release 'git が見つかりません。' }

if (-not $Mode) {
    Write-Host 'ホイール読み　配布用 zip の作成'
    Write-Host ''
    Write-Host '  1. 試しに作る（版もタグも変えません）'
    Write-Host '  2. 新しい版を公開する'
    Write-Host ''
    $ans = Read-Host '番号を入力してください'
    $Mode = @{ '1' = 'test'; '2' = 'publish' }[$ans.Trim()]
    if (-not $Mode) { Stop-Release '1 か 2 を入力してください。' }
}

$dirty = @(& git status --porcelain)

if ($Mode -eq 'test') {
    if ($dirty) { Write-Host '※ コミットしていない変更は、zip に入りません。' -ForegroundColor Yellow }
    $commit = (& git rev-parse HEAD).Trim()
    New-Package $commit "WheelReading-$(Get-AppVersion)-test-$($commit.Substring(0, 7))"
    Write-Host ''
    Write-Host '試し用なので、配らないでください（公開するときは「2. 新しい版を公開する」を使います）。'
    exit 0
}

# ===== 公開 =====
# CHANGELOG.md だけは、書きかけのままでよい（版のコミットに一緒に入れる）
$other = $dirty | Where-Object { $_.Substring(3).Trim('"') -ne 'CHANGELOG.md' }
if ($other) { Write-Host ($other -join "`n"); Stop-Release 'CHANGELOG.md 以外に、コミットしていない変更があります。先にコミットしてください。' }
$branch = (& git branch --show-current).Trim()
if ($branch -ne 'main') { Stop-Release "いまのブランチは「$branch」です。公開は main から行います。" }

$current = Get-AppVersion
$suggest = if (Test-Tag "v$current") { $v = [version]$current; '{0}.{1}.{2}' -f $v.Major, $v.Minor, ($v.Build + 1) } else { $current }
if (-not $Version) {
    Write-Host "いまの版: $current"
    $Version = (Read-Host "公開する版を入力してください（そのまま Enter で $suggest）").Trim()
    if (-not $Version) { $Version = $suggest }
}
if ($Version -notmatch '^\d+\.\d+\.\d+$') { Stop-Release '版は「1.2.3」の形で入力してください。' }
$tag = "v$Version"
if (Test-Tag $tag) { Stop-Release "タグ $tag はもうあります。別の版にしてください。" }
if ((Get-Content $logPath -Raw -Encoding UTF8) -notmatch "(?m)^## $([regex]::Escape($Version)) - \d{4}-\d{2}-\d{2}\r?$") {
    Stop-Release "CHANGELOG.md に「## $Version - $(Get-Date -Format yyyy-MM-dd)」の見出しと、変わったことを書いてから、もう一度実行してください。"
}

$base = (& git rev-parse HEAD).Trim()
$committed = $false
try {
    # 版を書き換えて、CHANGELOG.md と一緒にコミットする
    $asm = [IO.File]::ReadAllText($asmPath)
    $asm = $asm -replace '(Assembly(File)?Version\(")[^"]+("\))', "`${1}$Version.0`${3}" -replace '(AssemblyInformationalVersion\(")[^"]+("\))', "`${1}$Version`${2}"
    [IO.File]::WriteAllText($asmPath, $asm, $utf8)
    Invoke-Git add -- src/AssemblyInfo.cs CHANGELOG.md
    & git diff --cached --quiet
    if ($LASTEXITCODE -ne 0) { Invoke-Git commit -q -m "ホイール読み $Version"; $committed = $true }
    $commit = (& git rev-parse HEAD).Trim()

    New-Package $commit "WheelReading-$tag-check"   # 手元のものは確かめ用。配るのは、GitHub が作る Releases の zip
    Invoke-Git tag -a $tag -m "ホイール読み $Version" $commit
}
catch {
    Write-Host $_ -ForegroundColor Red
    $ErrorActionPreference = 'Continue'
    if ($committed) { & git reset -q --soft $base }   # 版のコミットだけ取り消す（CHANGELOG.md の書きかけは残る）
    & git restore --staged -- src/AssemblyInfo.cs CHANGELOG.md 2> $null
    & git checkout -q -- src/AssemblyInfo.cs 2> $null
    Stop-Release '公開をやめました。タグは付けていません。'
}

Write-Host ''
Write-Host "タグ $tag を付けました（コミット $($commit.Substring(0, 7))）。"
Write-Host 'GitHub に送ると、GitHub 上でもう一度ビルドとテストをして、Releases に zip と SHA-256 を載せます。'
Write-Host '※ release\ の zip は確かめ用です。人に配るときや、自分で使うときは、Releases の zip を使ってください（ビルドのたびに exe のハッシュが変わるため、Releases の SHA-256 と一致しません）。' -ForegroundColor Yellow
if (-not $Push) { $Push = (Read-Host 'いま GitHub に送りますか？ [y/N]').Trim() -eq 'y' }
if (-not $Push) {
    Write-Host '送っていません。あとで送るときは、次のコマンドを実行します:'
    Write-Host "  git push origin main $tag"
    exit 0
}
Invoke-Git push -q origin main $tag
$ErrorActionPreference = 'Continue'
$repo = (& gh repo view --json url -q .url 2> $null)
Write-Host '送りました。数分後に Releases に並びます。'
if ($repo) { Write-Host "  進み具合: $repo/actions"; Write-Host "  Releases: $repo/releases" }
