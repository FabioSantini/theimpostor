namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Response from OpenAI word validation.
/// </summary>
public class WordValidationResponse
{
    /// <summary>
    /// Whether the word is valid (related to the secret word).
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// LLM explanation of why the word is or isn't valid.
    /// </summary>
    public string Explanation { get; set; } = string.Empty;

    public static WordValidationResponse Valid(string explanation) => new()
    {
        IsValid = true,
        Explanation = explanation
    };

    public static WordValidationResponse Invalid(string explanation) => new()
    {
        IsValid = false,
        Explanation = explanation
    };
}
