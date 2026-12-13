namespace Translator;

internal sealed class ClearHistoryDialog : Form
{
    internal ClearHistoryDialog(bool sessionOnly)
    {
        Text = "Clear history";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(360, 148);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        BackColor = TranslatorForm.Background;
        ForeColor = TranslatorForm.Ink;

        var message = new Label
        {
            Text = sessionOnly
                ? "Clear this session's translations? Unreadable saved history will not be changed."
                : "Clear all saved translations? This cannot be undone.",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = Padding.Empty
        };
        var clear = TranslatorForm.ActionButton("Clear history", primary: true);
        clear.BackColor = Color.FromArgb(155, 45, 40);
        clear.ForeColor = Color.White;
        clear.FlatAppearance.MouseOverBackColor = Color.FromArgb(177, 54, 47);
        clear.FlatAppearance.MouseDownBackColor = Color.FromArgb(132, 36, 32);
        clear.DialogResult = DialogResult.OK;
        var cancel = TranslatorForm.ActionButton("Cancel");
        cancel.DialogResult = DialogResult.Cancel;

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = Padding.Empty
        };
        actions.Controls.Add(cancel);
        actions.Controls.Add(clear);
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(18)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.Controls.Add(message, 0, 0);
        root.Controls.Add(actions, 0, 1);
        Controls.Add(root);
        BackgroundFocus.Attach(this);
        AcceptButton = CancelButton = cancel;
        ActiveControl = cancel;
    }
}
