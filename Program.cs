namespace Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var instance = SingleInstanceGuard.TryAcquireForCurrentUser();
        if (instance is null)
        {
            MessageBox.Show("Translator is already running.", "Translator", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Hold the lock throughout the UI lifetime, before the saved history is opened.
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        using Stream iconStream = typeof(Program).Assembly.GetManifestResourceStream("Translator.AppIcon")!;
        using var icon = new Icon(iconStream);
        Application.Run(new TranslatorForm(new TranslationService(client), HistoryStore.ForCurrentUser()) { Icon = icon });
    }
}
