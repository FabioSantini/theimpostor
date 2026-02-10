using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Models;

namespace Impostor.Shared.Hub;

/// <summary>
/// Defines methods that the server can call on connected clients.
/// These are the SignalR callbacks from Server to Client.
/// </summary>
public interface IGameHubClient
{
    #region Lobby Events

    /// <summary>
    /// Called when a new player joins the game.
    /// </summary>
    Task PlayerJoined(Player player);

    /// <summary>
    /// Called when a player leaves the game.
    /// </summary>
    Task PlayerLeft(string nickname);

    /// <summary>
    /// Called when a disconnected player reconnects.
    /// </summary>
    Task PlayerReconnected(string nickname);

    /// <summary>
    /// Called when a player disconnects (timeout started).
    /// </summary>
    Task PlayerDisconnected(string nickname);

    /// <summary>
    /// Called when an AI player is added to the session.
    /// </summary>
    Task AIPlayerAdded(Player player);

    /// <summary>
    /// Called when an AI player is removed from the session.
    /// </summary>
    Task AIPlayerRemoved(string nickname);

    #endregion

    #region Game Events

    /// <summary>
    /// Called when the game starts.
    /// Contains role-specific information (impostor status, word visibility).
    /// </summary>
    Task GameStarted(GameStartedPayload payload);

    /// <summary>
    /// Called when it's a new player's turn.
    /// </summary>
    Task TurnChanged(string currentPlayerNickname, int currentRound, int totalRounds);

    /// <summary>
    /// Called when a player submits a word (broadcast to all).
    /// </summary>
    Task WordSubmitted(ChatMessage message);

    /// <summary>
    /// Called when a word submission is rejected (only to submitter).
    /// </summary>
    Task WordRejected(string word, string reason);

    #endregion

    #region Voting Events

    /// <summary>
    /// Called when voting phase begins.
    /// </summary>
    Task VotingStarted();

    /// <summary>
    /// Called when a player casts their vote (visible to all).
    /// </summary>
    Task VoteReceived(Vote vote);

    /// <summary>
    /// Called when all votes are in but impostor was not caught.
    /// </summary>
    Task ImpostorNotCaught(string votedPlayerNickname);

    /// <summary>
    /// Called when the impostor must guess the word.
    /// </summary>
    Task ImpostorMustGuess(string impostorNickname);

    #endregion

    #region Game End Events

    /// <summary>
    /// Called when the game ends.
    /// </summary>
    Task GameEnded(GameEndedResponse result);

    /// <summary>
    /// Called when a new game is created in the same session.
    /// </summary>
    Task NewGameCreated(string gameId);

    /// <summary>
    /// Called when the session ends.
    /// </summary>
    Task SessionEnded();

    #endregion

    #region Sync Events

    /// <summary>
    /// Called to sync the full session state (e.g., after reconnection).
    /// </summary>
    Task SyncState(Session session);

    /// <summary>
    /// Called when an error occurs.
    /// </summary>
    Task Error(string message);

    #endregion
}
