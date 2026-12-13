using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Translator;

internal sealed class TranslationService(HttpClient client)
{
    internal const int MaxTextBytes = 500;

    internal async Task<string> TranslateAsync(string text, string source, string target, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new TranslationException("Enter text to translate.");
        if (Encoding.UTF8.GetByteCount(text) > MaxTextBytes)
            throw new TranslationException("Shorten the text to 500 bytes or fewer.");
        if (source.Equals(target, StringComparison.OrdinalIgnoreCase))
            throw new TranslationException("Choose two different languages.");

        string query = Uri.EscapeDataString(text);
        string pair = Uri.EscapeDataString($"{source}|{target}");
        using var response = await client.GetAsync(
            $"https://api.mymemory.translated.net/get?q={query}&langpair={pair}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new TranslationException("MyMemory's usage limit was reached. Try again later.");
        if (!response.IsSuccessStatusCode)
            throw new TranslationException("The translation service is unavailable. Try again.");

        TranslationResponse? result;
        try
        {
            await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
            result = await JsonSerializer.DeserializeAsync<TranslationResponse>(body, cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            throw new TranslationException("The translation service sent an unreadable response. Try again.");
        }

        if (result is { QuotaFinished: true } or { Status: 429 })
            throw new TranslationException("MyMemory's usage limit was reached. Try again later.");
        // Validate the decoded result too: encoded whitespace is not a successful translation.
        string? translated = result is { Status: 200, Data.Text: string responseText }
            ? WebUtility.HtmlDecode(responseText)
            : null;
        if (string.IsNullOrWhiteSpace(translated))
            throw new TranslationException("MyMemory couldn't translate this text. Try again or choose another language pair.");

        return translated;
    }

    private sealed record TranslationResponse(
        [property: JsonPropertyName("responseStatus"), JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] int Status,
        [property: JsonPropertyName("responseData")] TranslationData? Data,
        [property: JsonPropertyName("quotaFinished")] bool? QuotaFinished);

    private sealed record TranslationData([property: JsonPropertyName("translatedText")] string? Text);
}

internal sealed class TranslationException(string message) : Exception(message);
