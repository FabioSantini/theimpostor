using Impostor.Shared.DTOs.Responses;

namespace Impostor.Server.Services;

/// <summary>
/// Service for OpenAI integration.
/// Handles word generation and validation.
/// </summary>
public interface IOpenAIService
{
    /// <summary>
    /// Generates a random word from the given categories in the specified language.
    /// </summary>
    /// <param name="categories">List of categories to choose from.</param>
    /// <param name="language">Language code (e.g., "en", "it").</param>
    /// <returns>The generated word.</returns>
    Task<string> GenerateWordAsync(List<string> categories, string language);

    /// <summary>
    /// Generates a hint word related to the secret word.
    /// </summary>
    /// <param name="secretWord">The secret word to generate a hint for.</param>
    /// <param name="language">Language code.</param>
    /// <returns>A hint word or phrase related to the secret word.</returns>
    Task<string> GenerateHintWordAsync(string secretWord, string language);

    /// <summary>
    /// Validates if a player's word is related to the secret word.
    /// </summary>
    /// <param name="secretWord">The secret word.</param>
    /// <param name="playerWord">The word submitted by the player.</param>
    /// <param name="language">Language code.</param>
    /// <returns>Validation result with explanation.</returns>
    Task<WordValidationResponse> ValidateWordAsync(string secretWord, string playerWord, string language);
}
