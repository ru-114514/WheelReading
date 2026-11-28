param([string]$Send = 'Key:13', [switch]$Tray)
# 総合テスト：WheelReading と DummyGame を起動し、本物の入力（SendInput）を流して DummyGame に届いた内容を確かめる。
# 数秒間、マウスカーソルとウィンドウの前面が動く。
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot '..\..\bin' | Resolve-Path
$prof = Join-Path $bin 'profiles'
$log = Join-Path $env:TEMP 'wheelreading_e2e.log'
Remove-Item $log -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $prof | Out-Null
$profFile = Join-Path $prof '_e2e_DummyGame.json'
@'
{"Name":"e2e","ExeName":"DummyGame.exe","Enabled":true,"Screens":["ふつう","バックログ"],
 "Rules":[
  {"Screen":"ふつう","Input":"WheelUp","PassToGame":true,"Send":"","NextScreen":"バックログ"},
  {"Screen":"ふつう","Input":"WheelDown","PassToGame":false,"Send":"__SEND__","NextScreen":""},
  {"Screen":"バックログ","Input":"RightClick","PassToGame":true,"Send":"","NextScreen":"ふつう"},
  {"Screen":"バックログ","Input":"Key:27","PassToGame":true,"Send":"","NextScreen":"ふつう"}],
 "HoldMs":40,"UseScanCode":true}
'@ -replace '__SEND__', $Send | Out-File -Encoding utf8 $profFile

Add-Type @'
using System; using System.Runtime.InteropServices;
public static class In {
  [StructLayout(LayoutKind.Sequential)] struct MI { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] struct KI { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Explicit)] struct U { [FieldOffset(0)] public MI mi; [FieldOffset(0)] public KI ki; }
  [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public U u; }
  [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int s);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  public struct RECT { public int L, T, R, B; }
  static void M(uint flags, int data) { var i = new INPUT { type = 0 }; i.u.mi.flags = flags; i.u.mi.data = (uint)data; SendInput(1, new[] { i }, Marshal.SizeOf(typeof(INPUT))); }
  public static void Wheel(int d) { M(0x800, d); }
  public static void RightClick() { M(0x8, 0); M(0x10, 0); }
  public static void LeftClick() { M(0x2, 0); M(0x4, 0); }
  public static void Key(ushort vk) { var i = new INPUT { type = 1 }; i.u.ki.vk = vk; SendInput(1, new[] { i }, Marshal.SizeOf(typeof(INPUT))); i.u.ki.flags = 2; SendInput(1, new[] { i }, Marshal.SizeOf(typeof(INPUT))); }
}
'@

$wbArgs = @(); if ($Tray) { $wbArgs = @('--tray') }   # -Tray: 自動起動と同じく、窓を出さずに始める
$wb = if ($Tray) { Start-Process (Join-Path $bin 'WheelReading.exe') -ArgumentList $wbArgs -PassThru } else { Start-Process (Join-Path $bin 'WheelReading.exe') -PassThru }
Start-Sleep -Milliseconds 1500
$wb.Refresh(); "app window visible: $($wb.MainWindowHandle -ne [IntPtr]::Zero)"
$game = Start-Process (Join-Path $bin 'DummyGame.exe') -ArgumentList "--log `"$log`"" -PassThru
Start-Sleep -Milliseconds 1500
$game.Refresh()
$h = $game.MainWindowHandle
[In]::SetForegroundWindow($h) | Out-Null
$r = New-Object In+RECT; [In]::GetWindowRect($h, [ref]$r) | Out-Null
[In]::SetCursorPos([int](($r.L + $r.R) / 2), [int](($r.T + $r.B) / 2)) | Out-Null
Start-Sleep -Milliseconds 300
[In]::LeftClick()   # クリックしてゲームを前に出す（ユーザーと同じ操作）
Start-Sleep -Milliseconds 800

function Step($name, [scriptblock]$act) { for ($i=0; $i -lt 20; $i++) { try { [IO.File]::AppendAllText($log, "# $name`n"); break } catch { Start-Sleep -Milliseconds 10 } }; & $act; Start-Sleep -Milliseconds 400 }
Step 'normal: wheel down x2' { [In]::Wheel(-120); Start-Sleep -Milliseconds 200; [In]::Wheel(-120) }
Step 'normal: wheel up (opens backlog)' { [In]::Wheel(120) }
Step 'backlog: wheel down x2' { [In]::Wheel(-120); Start-Sleep -Milliseconds 200; [In]::Wheel(-120) }
Step 'backlog: wheel up' { [In]::Wheel(120) }
Step 'backlog: Esc' { [In]::Key(0x1B) }
Step 'normal: wheel down' { [In]::Wheel(-120) }
Step 'normal: wheel up' { [In]::Wheel(120) }
Step 'backlog: right click' { [In]::RightClick() }
Step 'normal: wheel down (hi-res 40x3)' { [In]::Wheel(-40); [In]::Wheel(-40); [In]::Wheel(-40) }

Stop-Process -Id $game.Id -ErrorAction SilentlyContinue
Stop-Process -Id $wb.Id -ErrorAction SilentlyContinue
Remove-Item $profFile
Get-Content $log -Encoding UTF8
