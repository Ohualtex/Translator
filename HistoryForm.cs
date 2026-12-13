using System.ComponentModel;

namespace Translator;

internal sealed class HistoryForm : Form
{
    private readonly ListBox entries = new()
    {
        Dock = DockStyle.Fill,
        DrawMode = DrawMode.OwnerDrawFixed,
        IntegralHeight = false,
        ItemHeight = 66,
        BorderStyle = BorderStyle.None,
        BackColor = Color.White,
        AccessibleName = "Translation history"
    };
    private readonly TextBox original = TranslatorForm.Editor("Original text", readOnly: true);
    private readonly TextBox translation = TranslatorForm.Editor("Translated text", readOnly: true);
    private readonly Label details = new()
    {
        Text = "No translations yet.",
        Dock = DockStyle.Fill,
        ForeColor = TranslatorForm.Muted,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly BindingList<TranslationHistoryEntry> history;
    private readonly Func<int, bool> tryDelete;
    private readonly Func<bool> tryClear;
    private readonly Func<string?> getStorageWarning;
    private readonly bool sessionOnly;
    private readonly Label storageWarning = new()
    {
        AutoSize = true,
        ForeColor = Color.FromArgb(155, 45, 40),
        Margin = new Padding(3, 3, 3, 0),
        Visible = false
    };
    private readonly Button open = TranslatorForm.ActionButton("Open", primary: true);
    private readonly Button delete = TranslatorForm.ActionButton("Delete selected translation", icon: ActionIcon.Clear);
    private readonly Button clearHistory = TranslatorForm.ActionButton("Clear history");
    private readonly ToolTip actionTips = new();

    internal HistoryForm(BindingList<TranslationHistoryEntry> history, Func<int, bool> tryDelete,
        Func<bool> tryClear, Func<string?> getStorageWarning, bool sessionOnly = false)
    {
        this.history = history;
        this.tryDelete = tryDelete;
        this.tryClear = tryClear;
        this.getStorageWarning = getStorageWarning;
        this.sessionOnly = sessionOnly;
        Text = "Translation history";
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 460);
        MinimumSize = new Size(620, 370);
        ShowInTaskbar = false;
        BackColor = TranslatorForm.Background;
        ForeColor = TranslatorForm.Ink;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(18)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var preview = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = new Padding(10, 3, 3, 3) };
        preview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        preview.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        preview.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        preview.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        preview.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        preview.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        preview.Controls.Add(details, 0, 0);
        preview.Controls.Add(Caption("Source text"), 0, 1);
        preview.Controls.Add(EditorPanel(original), 0, 2);
        preview.Controls.Add(Caption("Translation"), 0, 3);
        preview.Controls.Add(EditorPanel(translation), 0, 4);

        var listBorder = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(1),
            BackColor = TranslatorForm.Border
        };
        listBorder.Controls.Add(entries);
        root.Controls.Add(listBorder, 0, 0);
        root.Controls.Add(preview, 1, 0);
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = Padding.Empty
        };
        actions.Controls.Add(open);
        actions.Controls.Add(delete);
        clearHistory.Anchor = AnchorStyles.Left;
        root.Controls.Add(clearHistory, 0, 1);
        root.Controls.Add(actions, 1, 1);
        root.Controls.Add(storageWarning, 0, 2);
        root.SetColumnSpan(storageWarning, 2);
        Controls.Add(root);
        BackgroundFocus.Attach(this);

        entries.DrawItem += DrawEntry;
        entries.SelectedIndexChanged += (_, _) => UpdatePreview();
        entries.DoubleClick += (_, _) => OpenEntry();
        open.Click += (_, _) => OpenEntry();
        delete.Click += (_, _) => DeleteEntry();
        clearHistory.Click += (_, _) => ClearHistory();
        actionTips.SetToolTip(delete, "Delete selected translation");
        actionTips.SetToolTip(clearHistory, sessionOnly ? "Clear session translations" : "Clear all saved translations");
        AcceptButton = open;
        entries.DataSource = history;
        history.ListChanged += HistoryChanged;
        UpdatePreview();
    }

    internal TranslationHistoryEntry? SelectedEntry => entries.SelectedItem as TranslationHistoryEntry;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            history.ListChanged -= HistoryChanged;
            actionTips.Dispose();
        }
        base.Dispose(disposing);
    }

    private void HistoryChanged(object? sender, ListChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        var entry = SelectedEntry;
        details.Text = entry is null ? "No translations yet." : $"{entry.Source.Name} → {entry.Target.Name}";
        original.Text = entry?.Original ?? "";
        translation.Text = entry?.Translation ?? "";
        open.Enabled = delete.Enabled = entry is not null;
        clearHistory.Enabled = history.Count > 0;
        storageWarning.Text = getStorageWarning() ?? "";
        storageWarning.Visible = storageWarning.Text.Length > 0;
        var inactive = Color.FromArgb(241, 245, 247);
        var normal = Color.FromArgb(232, 243, 253);
        delete.BackColor = delete.Enabled ? normal : inactive;
        clearHistory.BackColor = clearHistory.Enabled ? normal : inactive;
        open.BackColor = open.Enabled ? Color.FromArgb(184, 220, 250) : inactive;
    }

    private void DeleteEntry()
    {
        int index = entries.SelectedIndex;
        if (index < 0 || index >= history.Count) return;

        // Preserve the current selection when the deletion could not be saved.
        if (tryDelete(index)) entries.SelectedIndex = Math.Min(index, history.Count - 1);
        UpdatePreview();
    }

    private void ClearHistory()
    {
        if (history.Count == 0) return;
        using var confirmation = new ClearHistoryDialog(sessionOnly) { Font = Font, Icon = Icon };
        if (confirmation.ShowDialog(this) != DialogResult.OK) return;
        tryClear();
        UpdatePreview();
    }

    private void OpenEntry()
    {
        if (SelectedEntry is not null) DialogResult = DialogResult.OK;
    }

    private static void DrawEntry(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0) return;

        var entry = (TranslationHistoryEntry)list.Items[e.Index];
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using var background = new SolidBrush(selected ? Color.FromArgb(232, 243, 253) : Color.White);
        e.Graphics.FillRectangle(background, e.Bounds);
        Rectangle metadata = new(e.Bounds.X + 10, e.Bounds.Y + 6, Math.Max(0, e.Bounds.Width - 20), 23);
        Rectangle text = new(e.Bounds.X + 10, e.Bounds.Y + 30, Math.Max(0, e.Bounds.Width - 20), 28);
        const TextFormatFlags flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(e.Graphics, $"{entry.Source.Name} → {entry.Target.Name}  ·  {entry.TranslatedAt:HH:mm}",
            e.Font, metadata, TranslatorForm.Muted, flags);
        TextRenderer.DrawText(e.Graphics, entry.Original.ReplaceLineEndings(" "),
            e.Font, text, TranslatorForm.Ink, flags);

        if (selected)
        {
            using var accent = new SolidBrush(Color.FromArgb(97, 157, 209));
            e.Graphics.FillRectangle(accent, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
        }
    }

    private static Label Caption(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = TranslatorForm.Muted,
        Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        Margin = Padding.Empty
    };

    private static Panel EditorPanel(TextBox editor)
    {
        editor.ScrollBars = ScrollBars.Vertical;
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(9),
            Margin = Padding.Empty,
            BackColor = Color.White
        };
        panel.Controls.Add(editor);
        var outline = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(1),
            Margin = new Padding(0, 3, 0, 8),
            BackColor = TranslatorForm.Border
        };
        outline.Controls.Add(panel);
        return outline;
    }
}
