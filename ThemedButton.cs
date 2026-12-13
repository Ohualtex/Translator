namespace Translator;

internal class ThemedButton : Button
{
    private bool pointerFocus;

    // Keep the native button behavior, but replace its platform focus rectangle.
    protected override bool ShowFocusCues => false;

    // AcceptButton still handles Enter; do not add the native default-button border.
    public override void NotifyDefault(bool value) => base.NotifyDefault(false);

    protected override void OnGotFocus(EventArgs e)
    {
        pointerFocus = MouseButtons != MouseButtons.None;
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        pointerFocus = true;
        base.OnMouseDown(mevent);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs kevent)
    {
        pointerFocus = false;
        base.OnKeyDown(kevent);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!Focused || pointerFocus || !base.ShowFocusCues) return;

        // Keyboard navigation has a separate, subtle indicator in the application palette.
        using var pen = new Pen(Color.FromArgb(97, 157, 209));
        Rectangle bounds = Rectangle.Inflate(ClientRectangle, -2, -2);
        if (bounds.Width > 0 && bounds.Height > 0)
            e.Graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
    }
}
