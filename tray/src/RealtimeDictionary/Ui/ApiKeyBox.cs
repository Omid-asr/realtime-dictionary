using System.Drawing;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The simple box that asks for the Anthropic API key. The key is shown as dots,
/// goes straight to the encrypted store, and is never shown again.
/// </summary>
internal sealed class ApiKeyBox : Form
{
    private readonly TextBox _key = new() { UseSystemPasswordChar = true, Dock = DockStyle.Top, RightToLeft = RightToLeft.No };

    private ApiKeyBox()
    {
        Text = "Realtime Dictionary";
        Font = new Font("Segoe UI", 10);
        RightToLeft = RightToLeft.Yes;
        RightToLeftLayout = true;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 170);
        Padding = new Padding(16);

        var label = new Label
        {
            Text = "کلید Anthropic را اینجا بچسبانید. کلید رمزشده و فقط روی همین کامپیوتر نگه داشته می‌شود.",
            Dock = DockStyle.Top,
            Height = 56,
        };
        var ok = new Button { Text = "ذخیره", DialogResult = DialogResult.OK, Width = 110, Height = 34 };
        var cancel = new Button { Text = "بعداً", DialogResult = DialogResult.Cancel, Width = 110, Height = 34 };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        Controls.Add(_key);
        Controls.Add(label);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;
        ok.Enabled = false;
        _key.TextChanged += (_, _) => ok.Enabled = _key.Text.Trim().Length > 0;
    }

    /// <summary>Shows the box and stores the key when the user saves one.</summary>
    public static void AskAndSave(ApiKeyStore keys)
    {
        using var box = new ApiKeyBox();
        if (box.ShowDialog() == DialogResult.OK) keys.Save(box._key.Text);
    }
}
