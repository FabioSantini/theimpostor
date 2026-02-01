namespace Impostor.Shared.Constants;

/// <summary>
/// Predefined categories for word generation.
/// Categories are in English and will be used in OpenAI prompts.
/// OpenAI will generate words in the selected language.
/// </summary>
public static class Categories
{
    /// <summary>
    /// Default list of available categories.
    /// </summary>
    public static readonly IReadOnlyList<string> Default = new List<string>
    {
        "Animals",
        "Cities",
        "Sports",
        "Food",
        "Movies",
        "Music",
        "Professions",
        "Objects",
        "Nature",
        "Technology",
        "Countries",
        "Famous People",
        "Vehicles",
        "Clothing",
        "Furniture"
    }.AsReadOnly();

    /// <summary>
    /// Minimum number of categories that must be selected.
    /// </summary>
    public const int MinSelection = 1;

    /// <summary>
    /// Maximum number of categories that can be selected.
    /// </summary>
    public const int MaxSelection = 10;
}
