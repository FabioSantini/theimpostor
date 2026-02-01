namespace Impostor.Shared.Enums;

/// <summary>
/// Represents the current state of a game.
/// </summary>
public enum GameStatus
{
    /// <summary>
    /// Waiting for players to join before starting.
    /// </summary>
    Waiting,

    /// <summary>
    /// Game is in progress, players are submitting words.
    /// </summary>
    Playing,

    /// <summary>
    /// Players are voting for who they think is the impostor.
    /// </summary>
    Voting,

    /// <summary>
    /// Impostor was caught and must guess the secret word.
    /// </summary>
    GuessWord,

    /// <summary>
    /// Game has ended, results are displayed.
    /// </summary>
    Finished
}
