namespace Translator;

internal static class BackgroundFocus
{
    internal static void Attach(Form form, Control? interactiveLabel = null)
    {
        AttachTo(form);

        void AttachTo(Control control)
        {
            // Labels used as clickable editor hints must retain their own behavior.
            if (control != interactiveLabel && control is Form or Panel or Label)
                control.MouseDown += (_, e) =>
                {
                    if (e.Button == MouseButtons.Left) form.ActiveControl = null;
                };

            foreach (Control child in control.Controls)
                AttachTo(child);
        }
    }
}
