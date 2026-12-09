namespace Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        Application.Run(new TranslatorForm(new TranslationService(client)));
    }
}
