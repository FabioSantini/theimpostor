namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Response when the impostor guesses the secret word.
/// </summary>
public class GuessWordResponse
{
    /// <summary>
    /// Whether the guess was correct.
    /// </summary>
    public bool IsCorrect { get; set; }

    /// <summary>
    /// The actual secret word.
    /// </summary>
    public string SecretWord { get; set; } = string.Empty;

    /// <summary>
    /// The word that was guessed.
    /// </summary>
    public string GuessedWord { get; set; } = string.Empty;

    public static GuessWordResponse Correct(string secretWord, string guessedWord) => new()
    {
        IsCorrect = true,
        SecretWord = secretWord,
        GuessedWord = guessedWord
    };

    public static GuessWordResponse Incorrect(string secretWord, string guessedWord) => new()
    {
        IsCorrect = false,
        SecretWord = secretWord,
        GuessedWord = guessedWord
    };
}
