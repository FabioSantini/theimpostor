namespace Impostor.Shared.Models;

/// <summary>
/// Represents a player's vote for who they think is the impostor.
/// </summary>
public class Vote
{
    /// <summary>
    /// The player who cast the vote.
    /// </summary>
    public string VoterNickname { get; set; } = string.Empty;

    /// <summary>
    /// The player being voted as the impostor.
    /// </summary>
    public string VotedForNickname { get; set; } = string.Empty;

    /// <summary>
    /// When the vote was cast.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
