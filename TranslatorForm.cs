using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace Translator;

internal sealed class TranslatorForm : Form
{
    internal static readonly Color Background = Color.FromArgb(246, 248, 246);
    internal static readonly Color Ink = Color.FromArgb(24, 41, 46);
    internal static readonly Color Muted = Color.FromArgb(77, 98, 103);
    internal static readonly Color Border = Color.FromArgb(218, 228, 225);
    private static readonly Color Error = Color.FromArgb(155, 45, 40);
    private static readonly Language[] Languages =
    [
        new("English", "en"), new("French", "fr"), new("German", "de"), new("Italian", "it"),
        new("Portuguese", "pt"), new("Spanish", "es"), new("Turkish", "tr")
    ];

    private readonly TranslationService service;
    private readonly HistoryStore historyStore;
    private readonly Font formFont = new("Segoe UI", 10);
    private readonly Font editorFont = new("Segoe UI", 14);
    private readonly ComboBox sourceLanguage = LanguagePicker("Source language", "tr");
    private readonly ComboBox targetLanguage = LanguagePicker("Target language", "en");
    private readonly TextBox sourceText = Editor("Source text");
    private readonly TextBox resultText = Editor("Translated text", readOnly: true);
    private readonly Label placeholder = new() { Text = "Enter text to translate", AutoSize = true, ForeColor = Muted };
    private readonly Label byteCount = new() { AutoSize = true, ForeColor = Muted, Anchor = AnchorStyles.Left };
    private readonly Label status = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted };
    private readonly Button retryButton = ActionButton("Retry", primary: true);
    private readonly Button clear = ActionButton("Clear", icon: ActionIcon.Clear);
    private readonly Button historyButton = ActionButton("History", icon: ActionIcon.History);
    private readonly BindingList<TranslationHistoryEntry> history = [];
    private readonly Button copy = ActionButton("Copy", icon: ActionIcon.Copy);
    private readonly ToolTip actionTips = new();
    private readonly TableLayoutPanel cards = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
    private readonly Panel sourceCard;
    private readonly Panel resultCard;
    private CancellationTokenSource? request;
    private bool retry;
    private bool restoringHistory;
    private bool compact;
    private bool historyLoaded;
    private bool applyingHistoryEdit;
    private string? historyWarning;

    internal TranslatorForm(TranslationService service, HistoryStore historyStore)
    {
        this.service = service;
        this.historyStore = historyStore;
        Text = "Translator";
        StartPosition = FormStartPosition.CenterScreen;
        Font = formFont;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Background;
        ForeColor = Ink;
        ClientSize = new Size(940, 540);
        MinimumSize = new Size(510, 510);
        sourceText.Font = resultText.Font = placeholder.Font = editorFont;

        retryButton.Visible = false;
        var sourceFooter = Footer(byteCount, clear, retryButton);
        sourceCard = Card(sourceText, sourceFooter, placeholder);
        sourceCard.Margin = new Padding(0, 0, 7, 0);
        resultCard = Card(resultText, Footer(status, copy));
        BuildLayout();
        BackgroundFocus.Attach(this, placeholder);
        sourceText.TextChanged += async (_, _) => await InputChangedAsync();
        sourceText.GotFocus += (_, _) => UpdatePlaceholder();
        sourceText.LostFocus += (_, _) => UpdatePlaceholder();
        placeholder.Click += (_, _) => sourceText.Focus();
        sourceLanguage.SelectedIndexChanged += async (_, _) => await InputChangedAsync();
        targetLanguage.SelectedIndexChanged += async (_, _) => await InputChangedAsync();
        retryButton.Click += async (_, _) => await TranslateAsync(waitForTyping: false);
        clear.Click += (_, _) => { sourceText.Clear(); sourceText.Focus(); };
        copy.Click += (_, _) => CopyResult();
        historyButton.Click += (_, _) => OpenHistory();
        actionTips.SetToolTip(historyButton, "Translation history");
        actionTips.SetToolTip(clear, "Clear text");
        actionTips.SetToolTip(copy, "Copy translation");
        cards.SizeChanged += (_, _) => UpdateLayout();
        UpdateLayout();
        RefreshActions();
        LoadHistory();
        history.ListChanged += PersistHistory;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel) request?.Cancel();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            request?.Cancel();
            history.ListChanged -= PersistHistory;
        }
        base.Dispose(disposing);
        if (disposing)
        {
            actionTips.Dispose();
            formFont.Dispose();
            editorFont.Dispose();
        }
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(26, 18, 26, 26)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var languages = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Margin = Padding.Empty };
        languages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        languages.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        languages.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        languages.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));
        languages.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        languages.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var swap = ActionButton("Swap languages", icon: ActionIcon.Swap);
        swap.Anchor = AnchorStyles.None;
        swap.Margin = Padding.Empty;
        swap.Click += (_, _) => SwapLanguages();
        actionTips.SetToolTip(swap, "Swap languages");
        languages.Controls.Add(LanguageCaption("Source language"), 0, 0);
        languages.Controls.Add(LanguageCaption("Target language"), 2, 0);
        languages.Controls.Add(sourceLanguage, 0, 1);
        languages.Controls.Add(swap, 1, 1);
        languages.Controls.Add(targetLanguage, 2, 1);

        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 0));
        cards.Controls.Add(sourceCard, 0, 0);
        cards.Controls.Add(resultCard, 1, 0);
        root.Controls.Add(historyButton, 0, 0);
        root.Controls.Add(languages, 0, 1);
        root.Controls.Add(cards, 0, 2);
        Controls.Add(root);
    }

    private void UpdateLayout()
    {
        bool stack = cards.ClientSize.Width < LogicalToDeviceUnits(640);
        if (stack == compact) return;
        compact = stack;
        cards.SuspendLayout();
        cards.ColumnStyles[0].Width = compact ? 100 : 50;
        cards.ColumnStyles[1].Width = compact ? 0 : 50;
        cards.RowStyles[0].Height = compact ? 50 : 100;
        cards.RowStyles[1].Height = compact ? 50 : 0;
        cards.SetCellPosition(resultCard, new TableLayoutPanelCellPosition(compact ? 0 : 1, compact ? 1 : 0));
        sourceCard.Margin = compact ? new Padding(0, 0, 0, 7) : new Padding(0, 0, 7, 0);
        resultCard.Margin = compact ? new Padding(0, 7, 0, 0) : new Padding(7, 0, 0, 0);
        cards.ResumeLayout();
    }

    internal async Task TranslateAsync(bool waitForTyping = true)
    {
        if (request is not null || !CanTranslate()) return;
        using var pending = new CancellationTokenSource();
        request = pending;
        retry = false;
        RefreshActions();

        // Capture the input before waiting so a later edit cannot alter this request.
        string text = sourceText.Text;
        Language source = Selected(sourceLanguage);
        Language target = Selected(targetLanguage);
        try
        {
            if (waitForTyping)
                await Task.Delay(700, pending.Token);

            pending.Token.ThrowIfCancellationRequested();
            ShowStatus("Translating…");
            string result = await service.TranslateAsync(text, source.Code, target.Code, pending.Token);
            if (IsCurrentRequest(pending))
            {
                resultText.Text = result;
                ShowStatus("");
                history.Insert(0, new TranslationHistoryEntry(source, target, text, result, DateTimeOffset.Now));
            }
        }
        catch (OperationCanceledException) when (pending.IsCancellationRequested) { }
        catch (OperationCanceledException)
        {
            ShowFailure(pending, "The translation timed out. Try again.");
        }
        catch (HttpRequestException)
        {
            ShowFailure(pending, "Couldn't connect. Check your internet connection and try again.");
        }
        catch (TranslationException error)
        {
            ShowFailure(pending, error.Message);
        }
        finally
        {
            // An earlier request may finish after a newer one has started.
            if (ReferenceEquals(request, pending))
            {
                request = null;
                if (!IsDisposed && !Disposing) RefreshActions();
            }
        }
    }

    private async Task InputChangedAsync()
    {
        if (restoringHistory || IsDisposed || Disposing) return;
        CancelPendingRequest();
        retry = false;
        resultText.Clear();
        ShowStatus("");
        UpdatePlaceholder();
        RefreshActions();
        await TranslateAsync();
    }

    private void CancelPendingRequest()
    {
        var previous = request;
        request = null;
        previous?.Cancel();
    }

    private void LoadHistory()
    {
        try
        {
            foreach (var entry in historyStore.Load(Languages)) history.Add(entry);
            historyLoaded = true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            SetHistoryWarning("Couldn't load saved history. Changes will stay in this session.");
        }
    }

    private void PersistHistory(object? sender, ListChangedEventArgs e)
    {
        // Never replace a history file that could not be read on startup.
        if (!historyLoaded || applyingHistoryEdit) return;
        try
        {
            historyStore.Save(history);
            if (historyWarning is not null) SetHistoryWarning(null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            SetHistoryWarning("Couldn't save history. Changes may not be kept.");
        }
    }

    private void SetHistoryWarning(string? message)
    {
        string? previous = historyWarning;
        historyWarning = message;
        actionTips.SetToolTip(historyButton, message ?? "Translation history");
        actionTips.SetToolTip(status, message ?? "");
        if (message is not null || status.Text == previous) ShowStatus("");
    }

    private bool TryDeleteHistoryEntry(int index)
    {
        if (index < 0 || index >= history.Count) return false;
        var remaining = history.Where((_, position) => position != index).ToList();
        return TryApplyHistoryEdit(remaining, () => history.RemoveAt(index));
    }

    private bool TryClearHistory()
    {
        if (history.Count == 0) return false;
        return TryApplyHistoryEdit([], history.Clear);
    }

    private bool TryApplyHistoryEdit(IReadOnlyList<TranslationHistoryEntry> remaining, Action apply)
    {
        // Destructive changes are visible only after the saved list has been replaced successfully.
        // If the saved file was unreadable at startup, this list contains session-only records.
        if (historyLoaded)
        {
            try
            {
                historyStore.Save(remaining);
                if (historyWarning is not null) SetHistoryWarning(null);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                SetHistoryWarning("Couldn't delete saved history. No translations were deleted.");
                return false;
            }
        }

        applyingHistoryEdit = true;
        try { apply(); }
        finally { applyingHistoryEdit = false; }
        return true;
    }

    private void OpenHistory()
    {
        using var dialog = new HistoryForm(history, TryDeleteHistoryEntry, TryClearHistory, () => historyWarning, sessionOnly: !historyLoaded) { Font = formFont, Icon = Icon };
        if (dialog.ShowDialog(this) == DialogResult.OK && dialog.SelectedEntry is { } entry)
            RestoreHistory(entry);
    }

    internal void RestoreHistory(TranslationHistoryEntry entry)
    {
        CancelPendingRequest();
        retry = false;
        // Loading a previous result should not schedule a new automatic translation.
        restoringHistory = true;
        try
        {
            sourceLanguage.SelectedItem = entry.Source;
            targetLanguage.SelectedItem = entry.Target;
            sourceText.Text = entry.Original;
            resultText.Text = entry.Translation;
        }
        finally
        {
            restoringHistory = false;
        }
        ShowStatus("");
        UpdatePlaceholder();
        RefreshActions();
    }

    private bool IsCurrentRequest(CancellationTokenSource pending) =>
        !IsDisposed && !Disposing && ReferenceEquals(request, pending) && !pending.IsCancellationRequested;

    private void SwapLanguages()
    {
        int previousSource = sourceLanguage.SelectedIndex;
        sourceLanguage.SelectedIndex = targetLanguage.SelectedIndex;
        targetLanguage.SelectedIndex = previousSource;
    }

    private void CopyResult()
    {
        if (resultText.TextLength == 0) return;
        try
        {
            Clipboard.SetText(resultText.Text);
            ShowStatus("Copied.");
        }
        catch (ExternalException)
        {
            ShowStatus("Couldn't access the clipboard. Try again.", error: true);
        }
    }

    private void ShowFailure(CancellationTokenSource pending, string message)
    {
        if (!IsCurrentRequest(pending)) return;
        retry = true;
        ShowStatus(message, error: true);
    }

    private void ShowStatus(string message, bool error = false)
    {
        if (message.Length == 0 && historyWarning is not null)
        {
            message = historyWarning;
            error = true;
        }
        status.Text = message;
        status.ForeColor = error ? Error : Muted;
    }

    private void UpdatePlaceholder() => placeholder.Visible = sourceText.TextLength == 0 && !sourceText.Focused;

    private bool CanTranslate() => !string.IsNullOrWhiteSpace(sourceText.Text)
        && Encoding.UTF8.GetByteCount(sourceText.Text) <= TranslationService.MaxTextBytes
        && Selected(sourceLanguage) != Selected(targetLanguage);

    private void RefreshActions()
    {
        int bytes = Encoding.UTF8.GetByteCount(sourceText.Text);
        byteCount.Text = $"{bytes} / {TranslationService.MaxTextBytes} bytes";
        byteCount.ForeColor = bytes > TranslationService.MaxTextBytes ? Error : Muted;
        retryButton.Visible = retry;
        retryButton.Enabled = request is null && CanTranslate();
        copy.Enabled = resultText.TextLength > 0;
        clear.Enabled = sourceText.TextLength > 0;

        if (bytes > TranslationService.MaxTextBytes)
            ShowStatus("Shorten the text to 500 bytes or fewer.", error: true);
        else if (sourceText.TextLength > 0 && Selected(sourceLanguage) == Selected(targetLanguage))
            ShowStatus("Choose two different languages.", error: true);
    }

    private static Language Selected(ComboBox picker) => (Language)picker.SelectedItem!;

    private static ComboBox LanguagePicker(string name, string defaultCode)
    {
        var picker = new ComboBox
        {
            AccessibleName = name,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 24,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Margin = Padding.Empty
        };
        picker.FontChanged += (_, _) => picker.ItemHeight = Math.Max(
            picker.LogicalToDeviceUnits(24), picker.Font.Height + picker.LogicalToDeviceUnits(8));
        picker.DrawItem += (_, e) =>
        {
            // A closed selector retains its neutral surface; the list highlights its selected item.
            bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool keyboardFocus = (e.State & (DrawItemState.Focus | DrawItemState.NoFocusRect)) == DrawItemState.Focus;
            bool highlight = edit ? keyboardFocus : selected;
            using var background = new SolidBrush(highlight ? Color.FromArgb(232, 243, 253) : Color.White);
            e.Graphics.FillRectangle(background, e.Bounds);
            if (e.Index < 0 || e.Index >= picker.Items.Count) return;

            int inset = picker.LogicalToDeviceUnits(5);
            var textBounds = Rectangle.Inflate(e.Bounds, -inset, 0);
            if (textBounds.Width <= 0 || textBounds.Height <= 0) return;
            TextRenderer.DrawText(e.Graphics, picker.GetItemText(picker.Items[e.Index]), picker.Font,
                textBounds, Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        };
        picker.Items.AddRange(Languages);
        picker.SelectedItem = Languages.Single(language => language.Code == defaultCode);
        return picker;
    }

    private static Label LanguageCaption(string text) => new()
    {
        Text = text,
        ForeColor = Muted,
        AutoSize = true,
        Margin = Padding.Empty
    };

    private static Panel Card(TextBox editor, Control footer, Label? hint = null)
    {
        var outline = new Panel { Dock = DockStyle.Fill, BackColor = Border, Padding = new Padding(1), Margin = new Padding(7, 0, 0, 0) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.White, Padding = new Padding(14) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var area = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        area.Controls.Add(editor);
        if (hint is not null)
        {
            area.Controls.Add(hint);
            hint.BringToFront();
        }
        panel.Controls.Add(area, 0, 0);
        panel.Controls.Add(footer, 0, 1);
        outline.Controls.Add(panel);
        return outline;
    }

    private static Control Footer(Control first, params Button[] actions)
    {
        var footer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = actions.Length + 1, RowCount = 1, Margin = Padding.Empty };
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.Controls.Add(first, 0, 0);
        for (int index = 0; index < actions.Length; index++)
        {
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Controls.Add(actions[index], index + 1, 0);
        }
        return footer;
    }

    internal static TextBox Editor(string name, bool readOnly = false) => new()
    {
        AccessibleName = name,
        Multiline = true,
        ReadOnly = readOnly,
        BackColor = Color.White,
        ForeColor = Ink,
        BorderStyle = BorderStyle.None,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty,
        AcceptsReturn = !readOnly
    };

    internal static Button ActionButton(string text, bool primary = false, ActionIcon? icon = null)
    {
        Button button = icon is ActionIcon glyph ? new IconButton(glyph) : new ThemedButton();
        button.Text = icon is null ? text : "";
        button.AccessibleName = text;
        button.AutoSize = icon is null;
        button.MinimumSize = new Size(icon is null ? 62 : 42, 36);
        button.Size = button.MinimumSize;
        button.Padding = icon is null ? new Padding(7, 0, 7, 0) : Padding.Empty;
        button.Anchor = AnchorStyles.Right;
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = primary ? Color.FromArgb(184, 220, 250) : Color.FromArgb(232, 243, 253);
        button.ForeColor = Color.FromArgb(24, 59, 89);

        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(163, 207, 246) : Color.FromArgb(219, 236, 251);
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(145, 194, 237) : Color.FromArgb(203, 226, 248);
        return button;
    }

}
