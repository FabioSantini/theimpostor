namespace Impostor.Shared.Constants;

/// <summary>
/// Supported languages for word generation and validation.
/// </summary>
public static class Languages
{
    /// <summary>
    /// Dictionary of supported languages with their metadata.
    /// Key: language code (ISO 639-1)
    /// </summary>
    public static readonly IReadOnlyDictionary<string, LanguageInfo> Supported =
        new Dictionary<string, LanguageInfo>
        {
            { "en", new LanguageInfo("English", "English") },
            { "it", new LanguageInfo("Italiano", "Italian") },
            { "es", new LanguageInfo("Español", "Spanish") },
            { "fr", new LanguageInfo("Français", "French") },
            { "de", new LanguageInfo("Deutsch", "German") },
            { "pt", new LanguageInfo("Português", "Portuguese") }
        };

    /// <summary>
    /// Default language code.
    /// </summary>
    public const string DefaultCode = "en";

    /// <summary>
    /// Gets the language info for a given code, or default if not found.
    /// </summary>
    public static LanguageInfo GetLanguage(string code) =>
        Supported.TryGetValue(code, out var info) ? info : Supported[DefaultCode];

    /// <summary>
    /// Checks if a language code is supported.
    /// </summary>
    public static bool IsSupported(string code) => Supported.ContainsKey(code);
}

/// <summary>
/// Information about a supported language.
/// </summary>
/// <param name="NativeName">The language name in its native form (shown in UI dropdown).</param>
/// <param name="EnglishName">The language name in English (used in OpenAI prompts).</param>
public record LanguageInfo(string NativeName, string EnglishName);
