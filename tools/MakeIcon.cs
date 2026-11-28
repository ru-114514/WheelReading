// ビルド用：タスクトレイと同じ絵で exe 用の .ico を作る。使い方: MakeIcon.exe <出力パス>
static class MakeIcon
{
    static void Main(string[] args)
    {
        WheelReading.UI.Theme.WriteIco(args[0], WheelReading.UI.Theme.IconBlue, 16, 20, 24, 32, 40, 48, 64, 256);
    }
}
