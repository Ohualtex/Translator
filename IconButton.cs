using System.Drawing.Drawing2D;

namespace Translator;

internal enum ActionIcon
{
    History,
    Clear,
    Copy,
    Swap
}

internal sealed class IconButton(ActionIcon icon) : ThemedButton
{
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        // Draw the glyph in logical units so the icon stays crisp at different DPI settings.
        float scale = DeviceDpi / 96f;
        Graphics graphics = e.Graphics;
        GraphicsState state = graphics.Save();
        try
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform((ClientSize.Width - 24 * scale) / 2f,
                (ClientSize.Height - 24 * scale) / 2f);
            graphics.ScaleTransform(scale, scale);
            using var pen = new Pen(Enabled ? ForeColor : Color.FromArgb(140, 164, 185), 1.7f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            switch (icon)
            {
                case ActionIcon.History:
                    graphics.DrawArc(pen, 4, 4, 16, 16, 205, 310);
                    graphics.DrawLines(pen, [new PointF(3, 4), new PointF(3, 10), new PointF(9, 10)]);
                    graphics.DrawLines(pen, [new PointF(12, 7), new PointF(12, 12), new PointF(15.5f, 14)]);
                    break;
                case ActionIcon.Clear:
                    graphics.DrawLine(pen, 5, 7, 19, 7);
                    graphics.DrawLines(pen, [new PointF(9, 7), new PointF(9, 4), new PointF(15, 4), new PointF(15, 7)]);
                    graphics.DrawLines(pen, [new PointF(7, 7), new PointF(8, 20), new PointF(16, 20), new PointF(17, 7)]);
                    graphics.DrawLine(pen, 10.5f, 10, 10.8f, 17);
                    graphics.DrawLine(pen, 13.5f, 10, 13.2f, 17);
                    break;
                case ActionIcon.Swap:
                    graphics.DrawLine(pen, 4, 8, 19, 8);
                    graphics.DrawLines(pen, [new PointF(15, 4), new PointF(19, 8), new PointF(15, 12)]);
                    graphics.DrawLine(pen, 20, 16, 5, 16);
                    graphics.DrawLines(pen, [new PointF(9, 12), new PointF(5, 16), new PointF(9, 20)]);
                    break;
                case ActionIcon.Copy:
                    graphics.DrawLines(pen, [new PointF(8, 4), new PointF(20, 4), new PointF(20, 16)]);
                    graphics.DrawRectangle(pen, 4, 8, 12, 12);
                    break;
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }
}
