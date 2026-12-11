# Translator

Translator is a Windows Forms app that translates short texts between English, French, German, Italian, Portuguese, Spanish, and Turkish. Choose the source and target languages and enter text. Translation starts automatically after a short typing pause. You can swap the languages, clear the input, or copy the result. If translation fails, select **Retry**.

## Run locally

Install the .NET 10 SDK on Windows, then run `dotnet run --project Translator.csproj`.

## Translation provider

The app sends the source text and language pair to the [MyMemory API](https://mymemory.translated.net/doc/spec.php) over HTTPS. Translation requires internet access and uses the anonymous endpoint without an API key. MyMemory limits each request to 500 UTF-8 bytes and applies [usage quotas](https://mymemory.translated.net/doc/usagelimits.php).

The Windows Forms UI calls a separate translation service. The service sends requests asynchronously with `HttpClient` and reads responses with `System.Text.Json`.

## Screenshots

The screenshots show the app with a simulated translation response and a simulated connection failure.

![Wide view with Turkish input and an English translation](docs/screenshots/translation.png)

![Compact view with a connection error and retry action](docs/screenshots/connection-error.png)
