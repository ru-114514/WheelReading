# WheelReading のビルド。dotnet SDK 同梱のコンパイラで、Windows 標準の .NET Framework 4.8 向け exe を作る。
# 何もダウンロードしない。使い方: powershell -ExecutionPolicy Bypass -File build.ps1
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
# コンパイラ（csc.dll）は、PATH にある dotnet が知っている SDK のうち一番新しいものから使う
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'dotnet が見つかりません。.NET SDK を入れてください（https://dotnet.microsoft.com/）。' }
$sdk = & dotnet --list-sdks | ForEach-Object {
    if ($_ -match '^(\S+) \[(.+)\]$') { [pscustomobject]@{ Version = [version]($Matches[1] -replace '-.*', ''); Dir = Join-Path $Matches[2] $Matches[1] } }
} | Sort-Object Version | Select-Object -Last 1
if (-not $sdk) { throw '.NET SDK が見つかりません（dotnet --list-sdks が空です）。' }
$csc = Join-Path $sdk.Dir 'Roslyn\bincore\csc.dll'
if (-not (Test-Path $csc)) { throw "C# コンパイラが見つかりません: $csc" }
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Runtime.Serialization','System.Xml' |
    ForEach-Object { "/r:$fw\$_.dll" }
$out = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $out | Out-Null

function Invoke-Csc([string[]]$a) {
    & dotnet $csc /nologo /noconfig /nostdlib+ /langversion:latest /optimize+ /utf8output /codepage:65001 $refs @a
    if ($LASTEXITCODE -ne 0) { throw "compile failed" }
}

# src\Core は画面もフックも使わない部分。単体テストはここだけを一緒にコンパイルする（UI を参照したらここで失敗する）
$core = Get-ChildItem "$root\src\Core" -Filter *.cs | ForEach-Object FullName
$app = Get-ChildItem "$root\src" -Recurse -Filter *.cs | ForEach-Object FullName

$unit = Get-ChildItem "$root\tests\Unit" -Filter *.cs | ForEach-Object FullName
Invoke-Csc (@('/target:exe', "/out:$out\WheelReading.Tests.exe") + $core + $unit)
if ($Test) { & "$out\WheelReading.Tests.exe"; if ($LASTEXITCODE -ne 0) { throw 'tests failed' } }

# exe のアイコン（タスクトレイと同じ絵）を作る
Invoke-Csc (@('/target:exe', "/out:$out\MakeIcon.exe") + "$root\src\UI\Theme\Theme.cs" + "$root\tools\MakeIcon.cs")   # Theme.cs は単独でコンパイルできるように保つ
& "$out\MakeIcon.exe" "$out\app.ico"
if ($LASTEXITCODE -ne 0) { throw 'icon failed' }

Invoke-Csc (@('/target:winexe', "/out:$out\WheelReading.exe", "/win32manifest:$root\src\app.manifest", "/win32icon:$out\app.ico") + $app)
Invoke-Csc (@('/target:winexe', "/out:$out\DummyGame.exe") + "$root\tests\E2E\DummyGame.cs")   # 総合テスト（tests\E2E\e2e.ps1）用の偽ゲーム
# 配る用のフォルダ（アプリ本体と説明書だけ）
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item "$out\WheelReading.exe" $dist -Force
Copy-Item "$root\docs\はじめにお読みください.txt" $dist -Force
Copy-Item "$root\LICENSE" $dist -Force   # MIT ライセンスの文面は、配るものに付ける決まり
Remove-Item (Join-Path $dist 'はじめにお読みください.md') -ErrorAction SilentlyContinue   # 前の版の説明書
# exe 名を WheelReading.exe にそろえる前の exe（ホイール読み.exe と、途中の WheelBridge.exe）を消す
foreach ($old in 'ホイール読み.exe', 'WheelBridge.exe') { Remove-Item (Join-Path $dist $old), (Join-Path $out $old) -ErrorAction SilentlyContinue }
Remove-Item (Join-Path $out 'WheelBridge.Tests.exe') -ErrorAction SilentlyContinue
Get-Item "$dist\WheelReading.exe" | Select-Object Name, Length
