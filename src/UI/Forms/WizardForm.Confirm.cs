using System.Drawing;
using System.Windows.Forms;

namespace WheelReading.UI
{
    /// <summary>ウィザード ⑤：保存する内容を図で確かめる。</summary>
    partial class WizardForm
    {
        FlowDiagram _diagram;
        Label _confirmNote;

        void BuildConfirmPage()
        {
            var p = NewPanel();
            _diagram = new FlowDiagram { Bounds = new Rectangle(Theme.P(0, 0), Theme.S(828, 300)) };
            _confirmNote = Theme.Label("", 10.5f, Theme.Orange, true);
            _confirmNote.Bounds = new Rectangle(Theme.P(0, 312), Theme.S(828, 70));
            p.Controls.AddRange(new Control[] { _diagram, _confirmNote });
            _pages.Add(new Page
            {
                Question = "この内容で保存しますか？",
                Hint = "保存後、すぐにゲームで試せます。修正する場合は「戻る」を押します。",
                Panel = p,
                OnShow = () =>
                {
                    _diagram.Profile = BuildProfile();
                    _confirmNote.Text = string.Join("\n", ReadChoices().ConfirmNotes(_original != null && _original.ManuallyEdited));
                }
            });
        }
    }
}
