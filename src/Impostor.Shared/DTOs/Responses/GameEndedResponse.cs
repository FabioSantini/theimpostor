using Impostor.Shared.Models;

namespace Impostor.Shared.DTOs.Responses;

/// <summary>
/// Response sent when a game ends.
/// </summary>
public class GameEndedResponse
{
    /// <summary>
    /// Winner of the game: "impostor" or "players".
    /// </summary>
    public string Winner { get; set; } = string.Empty;

    /// <summary>
    /// Nickname of the impostor.
    /// </summary>
    public string ImpostorNickname { get; set; } = string.Empty;

    /// <summary>
    /// The secret word that was used.
    /// </summary>
    public string SecretWord { get; set; } = string.Empty;

    /// <summary>
    /// The hint word that was shown to the impostor (if enabled).
    /// </summary>
    public string? HintWord { get; set; }

    /// <summary>
    /// Who received the most votes.
    /// </summary>
    public string MostVotedPlayer { get; set; } = string.Empty;

    /// <summary>
    /// Number of votes the most voted player received.
    /// </summary>
    public int VoteCount { get; set; }

    /// <summary>
    /// The word the impostor guessed (if they had to guess).
    /// </summary>
    public string? ImpostorGuess { get; set; }

    /// <summary>
    /// Whether the impostor correctly guessed the word.
    /// </summary>
    public bool? ImpostorGuessedCorrectly { get; set; }

    /// <summary>
    /// Updated player list with wins/losses.
    /// </summary>
    public List<Player> UpdatedPlayers { get; set; } = new();

    /// <summary>
    /// Reason for the outcome.
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Creates response when impostor was not caught.
    /// </summary>
    public static GameEndedResponse ImpostorWonByNotBeingCaught(
        string impostorNickname,
        string secretWord,
        string? hintWord,
        string mostVotedPlayer,
        int voteCount,
        List<Player> players) => new()
    {
        Winner = "impostor",
        ImpostorNickname = impostorNickname,
        SecretWord = secretWord,
        HintWord = hintWord,
        MostVotedPlayer = mostVotedPlayer,
        VoteCount = voteCount,
        UpdatedPlayers = players,
        Reason = $"The impostor was not caught! Players voted for {mostVotedPlayer}."
    };

    /// <summary>
    /// Creates response when impostor guessed the word correctly.
    /// </summary>
    public static GameEndedResponse ImpostorWonByGuessing(
        string impostorNickname,
        string secretWord,
        string? hintWord,
        string guess,
        List<Player> players) => new()
    {
        Winner = "impostor",
        ImpostorNickname = impostorNickname,
        SecretWord = secretWord,
        HintWord = hintWord,
        MostVotedPlayer = impostorNickname,
        ImpostorGuess = guess,
        ImpostorGuessedCorrectly = true,
        UpdatedPlayers = players,
        Reason = $"The impostor was caught but guessed the word correctly!"
    };

    /// <summary>
    /// Creates response when players caught the impostor and they failed to guess.
    /// </summary>
    public static GameEndedResponse PlayersWon(
        string impostorNickname,
        string secretWord,
        string? hintWord,
        string? guess,
        List<Player> players) => new()
    {
        Winner = "players",
        ImpostorNickname = impostorNickname,
        SecretWord = secretWord,
        HintWord = hintWord,
        MostVotedPlayer = impostorNickname,
        ImpostorGuess = guess,
        ImpostorGuessedCorrectly = false,
        UpdatedPlayers = players,
        Reason = guess != null
            ? $"The impostor was caught and guessed '{guess}' incorrectly!"
            : "The impostor was caught and failed to guess the word!"
    };
}
