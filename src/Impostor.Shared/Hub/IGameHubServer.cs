using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Shared.Hub;

/// <summary>
/// Defines methods that clients can call on the server.
/// These are the SignalR methods from Client to Server.
/// </summary>
public interface IGameHubServer
{
    #region Lobby Operations

    /// <summary>
    /// Creates a new game session.
    /// </summary>
    /// <returns>The created session with IDs for sharing.</returns>
    Task<CreateGameResponse> CreateGame(CreateGameRequest request);

    /// <summary>
    /// Joins an existing game.
    /// </summary>
    /// <returns>The current session state.</returns>
    Task<JoinGameResponse> JoinGame(JoinGameRequest request);

    /// <summary>
    /// Leaves the current game.
    /// </summary>
    Task LeaveGame(string sessionId, string nickname);

    /// <summary>
    /// Gets the list of open games in the lobby.
    /// </summary>
    Task<List<OpenGameInfo>> GetOpenGames();

    #endregion

    #region Game Operations

    /// <summary>
    /// Starts the game (creator only).
    /// </summary>
    Task StartGame(string sessionId);

    /// <summary>
    /// Submits a word during the player's turn.
    /// </summary>
    Task<WordValidationResponse> SubmitWord(SubmitWordRequest request);

    /// <summary>
    /// Ends the rounds and starts voting (creator only, for infinite games).
    /// </summary>
    Task EndRoundsAndVote(string sessionId);

    #endregion

    #region Voting Operations

    /// <summary>
    /// Casts a vote for who the player thinks is the impostor.
    /// </summary>
    Task Vote(VoteRequest request);

    /// <summary>
    /// Impostor's attempt to guess the secret word.
    /// </summary>
    Task<GuessWordResponse> GuessWord(GuessWordRequest request);

    #endregion

    #region Session Operations

    /// <summary>
    /// Starts a new game in the same session (creator only).
    /// </summary>
    Task StartNewGame(string sessionId);

    /// <summary>
    /// Ends the entire session (creator only).
    /// </summary>
    Task EndSession(string sessionId);

    #endregion

    #region Reconnection

    /// <summary>
    /// Attempts to reconnect to an existing game.
    /// </summary>
    /// <returns>The current session state if reconnection is successful, null otherwise.</returns>
    Task<Session?> Reconnect(string sessionId, string gameId, string nickname);

    #endregion

    #region AI Players

    /// <summary>
    /// Adds an AI player to the session (creator only).
    /// </summary>
    Task<Player?> AddAIPlayer(string sessionId, AIDifficulty difficulty);

    /// <summary>
    /// Removes an AI player from the session (creator only).
    /// </summary>
    Task<bool> RemoveAIPlayer(string sessionId, string nickname);

    #endregion
}
