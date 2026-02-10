using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Service for AI player actions - word generation, voting, and guessing.
/// </summary>
public interface IAIPlayerService
{
    /// <summary>
    /// Generates a word for an AI player's turn.
    /// </summary>
    /// <param name="game">The current game state.</param>
    /// <param name="aiPlayer">The AI player taking the turn.</param>
    /// <param name="secretWord">The secret word (null if AI is impostor).</param>
    /// <param name="hintWord">The hint word (for impostor AI).</param>
    /// <param name="language">The game language.</param>
    /// <returns>The generated word.</returns>
    Task<string> GenerateWordAsync(Game game, Player aiPlayer, string? secretWord, string? hintWord, string language);

    /// <summary>
    /// Generates a vote for an AI player.
    /// </summary>
    /// <param name="game">The current game state.</param>
    /// <param name="aiPlayer">The AI player voting.</param>
    /// <param name="secretWord">The secret word.</param>
    /// <param name="language">The game language.</param>
    /// <returns>The nickname of the player to vote for.</returns>
    Task<string> GenerateVoteAsync(Game game, Player aiPlayer, string secretWord, string language);

    /// <summary>
    /// Generates a guess for the secret word when AI impostor is caught.
    /// </summary>
    /// <param name="game">The current game state.</param>
    /// <param name="hintWord">The hint word.</param>
    /// <param name="difficulty">The AI difficulty level.</param>
    /// <param name="language">The game language.</param>
    /// <returns>The guessed word.</returns>
    Task<string> GuessSecretWordAsync(Game game, string hintWord, AIDifficulty difficulty, string language);

    /// <summary>
    /// Generates a unique name for an AI player.
    /// </summary>
    /// <param name="existingPlayers">List of existing players to avoid name conflicts.</param>
    /// <returns>A unique AI player name.</returns>
    string GenerateAIName(List<Player> existingPlayers);
}
