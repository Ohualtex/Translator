namespace Translator;

internal sealed record Language(string Name, string Code)
{
    public override string ToString() => Name;
}

internal sealed record TranslationHistoryEntry(
    Language Source, Language Target, string Original, string Translation, DateTimeOffset TranslatedAt)
{
    public override string ToString() => $"{Source.Name} → {Target.Name}: {Original}";
}
