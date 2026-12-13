# Translator

Translator is a Windows Forms app that translates short texts between English, French, German, Italian, Portuguese, Spanish, and Turkish. Choose the source and target languages, then enter text in the source panel.

## Features

- Automatic translation after a 700 ms typing pause or a language change.
- Pending requests are cancelled when the input changes so earlier responses cannot overwrite the latest translation.
- Theme-consistent language selectors with a centered swap icon, plus compact history, clear, and copy actions with tooltips.
- Theme-consistent button focus, with keyboard navigation and focus dismissal when clicking empty space.
- Persistent translation history with language pairs, timestamps, and full source and result previews.
- Reopen previous translations without sending another request. Delete individual entries or clear all history with confirmation.
- Single-instance operation and safe history updates that preserve records if a deletion cannot be saved.
- Side-by-side text panels in wide windows and stacked panels in compact windows.
- A retry action for translation errors and a visible UTF-8 byte counter.

## Download

Download the Windows x64 ZIP from the [latest release](https://github.com/Ohualtex/Translator/releases/latest), extract it, and run `Translator.exe`. The self-contained package does not require a separate .NET runtime installation.

## Run locally

Install the .NET 10 SDK on Windows and run `dotnet run --project Translator.csproj --configuration Release` from the project directory.

## Local history

Successful translations are saved automatically in `%LOCALAPPDATA%\Translator\history.json` as plain JSON. The history is restored the next time the app starts. Use the history window to reopen or delete individual entries, or clear all saved translations.

History is stored within the local Windows user profile. It is not synced to a cloud account. If the history file cannot be read, the app preserves it and uses session-only history with a warning.

## Translation provider

The app sends the source text and language pair to the [MyMemory API](https://mymemory.translated.net/doc/spec.php) over HTTPS. Translation requires internet access and uses the anonymous endpoint without an API key. MyMemory limits each request to 500 UTF-8 bytes and applies [usage quotas](https://mymemory.translated.net/doc/usagelimits.php).

The Windows Forms UI calls a separate translation service. The service sends requests asynchronously with `HttpClient` and reads responses with `System.Text.Json`.

## Screenshots

The screenshots show the current app using simulated translation responses and a simulated connection failure.

![Wide view with Turkish input and an English translation](docs/screenshots/translation.png)

![Saved translation history with preview and management actions](docs/screenshots/history.png)

![Compact view with a connection error and retry action](docs/screenshots/connection-error.png)
