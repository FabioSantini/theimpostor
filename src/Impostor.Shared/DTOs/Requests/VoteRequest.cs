namespace Impostor.Shared.DTOs.Requests;

/// <summary>
/// Request to cast a vote for who is the impostor.
/// </summary>
public class VoteRequest
{
    /// <summary>
    /// Session ID.
    /// </summary>
    public string SessionId { get; set; } = string.Empty;

    /// <summary>
    /// Game ID.
    /// </summary>
    public string GameId { get; set; } = string.Empty;

    /// <summary>
    /// Nickname of the player casting the vote.
    /// </summary>
    public string VoterNickname { get; set; } = string.Empty;

    /// <summary>
    /// Nickname of the player being voted as impostor.
    /// </summary>
    public string VotedForNickname { get; set; } = string.Empty;
}
