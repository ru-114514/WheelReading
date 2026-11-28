using System.Reflection;
using System.Runtime.InteropServices;

// Windows の部品（DLL）は System32 からだけ読み込む。
// exe と同じフォルダ（例：「ダウンロード」）に置かれた同じ名前の偽の DLL を読み込まないようにするため。
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

[assembly: AssemblyTitle("ホイール読み")]
[assembly: AssemblyDescription("古いPCノベルゲームで、下ホイールで文章を読み進めるためのツール")]
[assembly: AssemblyProduct("ホイール読み")]
[assembly: AssemblyCopyright("Copyright (c) 2026 ru-114514 / MIT License")]
// バージョンを上げるときは、ここと CHANGELOG.md をそろえる
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]
[assembly: AssemblyInformationalVersion("1.0.1")]
