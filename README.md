# Translator

Translator is a Windows Forms app that translates short texts between English, French, German, Italian, Portuguese, Spanish, and Turkish. Choose the source and target languages, then enter text in the source panel.

## Features

- Automatic translation after a 700 ms typing pause or a language change.
- Pending requests are cancelled when the input changes so earlier responses cannot overwrite the latest translation.
- Swap languages, clear the source text, and copy the result.
- Side-by-side text panels in wide windows and stacked panels in compact windows.
- A retry action for translation errors and a visible UTF-8 byte counter.

## Run locally

Install the .NET 10 SDK on Windows and run `dotnet run --project Translator.csproj --configuration Release` from the project directory.

## Translation provider

The app sends the source text and language pair to the [MyMemory API](https://mymemory.translated.net/doc/spec.php) over HTTPS. Translation requires internet access and uses the anonymous endpoint without an API key. MyMemory limits each request to 500 UTF-8 bytes and applies [usage quotas](https://mymemory.translated.net/doc/usagelimits.php).

The Windows Forms UI calls a separate translation service. The service sends requests asynchronously with `HttpClient` and reads responses with `System.Text.Json`.

## Screenshots

The screenshots show the current app with its new icon, using a simulated translation response and a simulated connection failure.

![Wide view with Turkish input and an English translation](docs/screenshots/translation.png)

![Compact view with a connection error and retry action](docs/screenshots/connection-error.png)
