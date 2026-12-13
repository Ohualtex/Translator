namespace Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        using Stream iconStream = typeof(Program).Assembly.GetManifestResourceStream("Translator.AppIcon")!;
        using var icon = new Icon(iconStream);
        Application.Run(new TranslatorForm(new TranslationService(client), HistoryStore.ForCurrentUser()) { Icon = icon });
    }
}
