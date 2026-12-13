# Translator

Translator is a Windows Forms app that translates short texts between English, French, German, Italian, Portuguese, Spanish, and Turkish. Choose the source and target languages, then enter text in the source panel.

## Features

- Automatic translation after a 700 ms typing pause or a language change.
- Pending requests are cancelled when the input changes so earlier responses cannot overwrite the latest translation.
- Aligned language selectors with a centered swap icon, plus compact history, clear, and copy actions with tooltips.
- Theme-consistent button focus, with keyboard navigation and focus dismissal when clicking empty space.
- Session translation history with language pairs, timestamps, and full source and result previews.
- Reopen a previous translation without sending another request. History stays in memory and is cleared when the app closes.
- Side-by-side text panels in wide windows and stacked panels in compact windows.
- A retry action for translation errors and a visible UTF-8 byte counter.

## Download

Download the Windows x64 ZIP from the [latest release](https://github.com/Ohualtex/Translator/releases/latest), extract it, and run `Translator.exe`. The self-contained package does not require a separate .NET runtime installation.

## Run locally

Install the .NET 10 SDK on Windows and run `dotnet run --project Translator.csproj --configuration Release` from the project directory.

## Translation provider

The app sends the source text and language pair to the [MyMemory API](https://mymemory.translated.net/doc/spec.php) over HTTPS. Translation requires internet access and uses the anonymous endpoint without an API key. MyMemory limits each request to 500 UTF-8 bytes and applies [usage quotas](https://mymemory.translated.net/doc/usagelimits.php).

The Windows Forms UI calls a separate translation service. The service sends requests asynchronously with `HttpClient` and reads responses with `System.Text.Json`.

## Screenshots

The screenshots show the current app using simulated translation responses and a simulated connection failure.

![Wide view with Turkish input and an English translation](docs/screenshots/translation.png)

![Session translation history with a selected translation](docs/screenshots/history.png)

![Compact view with a connection error and retry action](docs/screenshots/connection-error.png)
