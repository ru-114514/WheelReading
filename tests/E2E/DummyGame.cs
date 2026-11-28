// テスト用のダミーゲーム。「上下どちらのホイールでもバックログが開く」古いノベルゲームの真似をする。
//  ふつう：Enter / Space / 左クリックで文章が進む。ホイールを回すとバックログが開く。
//  バックログ：ホイールで行が動く。右クリック / Esc で閉じる。
// 引数 --log <path> を付けると、受け取った入力をそのファイルに追記する（自動テスト用）。
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

static class DummyGame
{
    [STAThread]
    static void Main(string[] args)
    {
        string log = args.Length >= 2 && args[0] == "--log" ? args[1] : null;
        Application.EnableVisualStyles();
        Application.Run(new GameForm(log));
    }
}

class GameForm : Form
{
    readonly string _log;
    readonly Label _view;
    int _line = 1, _scroll;
    bool _backlog;

    public GameForm(string log)
    {
        _log = log;
        Text = "DummyGame";
        ClientSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        _view = new Label { Dock = DockStyle.Fill, Font = new Font("Meiryo UI", 16f), TextAlign = ContentAlignment.MiddleCenter };
        Controls.Add(_view);
        MouseWheel += (s, e) => OnWheel(e.Delta);
        _view.MouseDown += (s, e) => OnClickAny(e.Button);
        KeyDown += (s, e) => OnKey(e.KeyCode);
        Draw();
    }

    void Log(string s)
    {
        if (_log == null) return;
        for (int i = 0; i < 20; i++)
        {
            try { File.AppendAllText(_log, s + "\n"); return; }
            catch (IOException) { System.Threading.Thread.Sleep(10); }
        }
    }

    void OnWheel(int delta)
    {
        Log("wheel " + delta + " state=" + (_backlog ? "backlog" : "normal"));
        if (!_backlog) { _backlog = true; _scroll = 0; }
        else _scroll += delta > 0 ? -1 : 1;
        Draw();
    }

    void OnClickAny(MouseButtons b)
    {
        Log("mouse " + b + " state=" + (_backlog ? "backlog" : "normal"));
        if (b == MouseButtons.Right && _backlog) _backlog = false;
        else if (b == MouseButtons.Left && !_backlog) _line++;
        Draw();
    }

    void OnKey(Keys k)
    {
        Log("key " + k + " state=" + (_backlog ? "backlog" : "normal"));
        if (_backlog && k == Keys.Escape) _backlog = false;
        else if (!_backlog && (k == Keys.Enter || k == Keys.Space)) _line++;
        Draw();
    }

    void Draw()
    {
        _view.BackColor = _backlog ? Color.FromArgb(60, 40, 90) : Color.FromArgb(250, 248, 240);
        _view.ForeColor = _backlog ? Color.White : Color.Black;
        _view.Text = _backlog
            ? "【バックログ】\nスクロール位置 " + _scroll + "\n（右クリック / Esc で閉じる）"
            : "文章 " + _line + " 行目\n（Enter / Space / 左クリックで進む）\n（ホイールでバックログ）";
    }
}
