using Impostor.Server.Services;
using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Hub;
using Impostor.Shared.Models;
using Microsoft.AspNetCore.SignalR;

namespace Impostor.Server.Hubs;

/// <summary>
/// SignalR Hub for real-time game communication.
/// </summary>
public class GameHub : Hub<IGameHubClient>, IGameHubServer
{
    private readonly IGameService _gameService;
    private readonly IAIOrchestrator _aiOrchestrator;
    private readonly ILogger<GameHub> _logger;

    // Maps ConnectionId -> (SessionId, Nickname)
    private static readonly Dictionary<string, (string SessionId, string Nickname)> _connections = new();
    private static readonly object _lock = new();

    public GameHub(IGameService gameService, IAIOrchestrator aiOrchestrator, ILogger<GameHub> logger)
    {
        _gameService = gameService;
        _aiOrchestrator = aiOrchestrator;
        _logger = logger;
    }

    #region Connection Management

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation(">>> Client CONNECTED: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connectionId = Context.ConnectionId;

        _logger.LogInformation(">>> Client DISCONNECTED: {ConnectionId}, Exception: {Exception}",
            connectionId, exception?.Message ?? "none");

        // Find and update player connection status
        (string SessionId, string Nickname)? info;

        lock (_lock)
        {
            if (_connections.TryGetValue(connectionId, out var connInfo))
            {
                info = connInfo;
                _connections.Remove(connectionId);
            }
            else
            {
                info = null;
            }
        }

        if (info.HasValue)
        {
            var session = await _gameService.UpdatePlayerConnectionAsync(
                info.Value.SessionId,
                info.Value.Nickname,
                false);

            if (session != null)
            {
                await Clients.Group(GetGroupName(info.Value.SessionId))
                    .PlayerDisconnected(info.Value.Nickname);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    private void RegisterConnection(string sessionId, string nickname)
    {
        lock (_lock)
        {
            _connections[Context.ConnectionId] = (sessionId, nickname);
        }
    }

    private string GetGroupName(string sessionId) => $"session-{sessionId}";

    #endregion

    #region Lobby Operations

    public async Task<CreateGameResponse> CreateGame(CreateGameRequest request)
    {
        var baseUrl = GetBaseUrl();
        var response = await _gameService.CreateGameAsync(request, baseUrl);

        if (response.Success && response.Session != null)
        {
            var groupName = GetGroupName(response.SessionId);

            // Join SignalR group
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Register connection
            RegisterConnection(response.SessionId, request.Nickname);

            _logger.LogInformation(
                ">>> CREATOR {Nickname} added to group {Group} with ConnectionId={ConnectionId}",
                request.Nickname, groupName, Context.ConnectionId);

            _logger.LogInformation(
                "Game created: Session={SessionId}, Game={GameId}",
                response.SessionId, response.GameId);
        }

        return response;
    }

    public async Task<JoinGameResponse> JoinGame(JoinGameRequest request)
    {
        var response = await _gameService.JoinGameAsync(request);

        if (response.Success && response.Session != null)
        {
            var groupName = GetGroupName(request.SessionId);

            // Join SignalR group
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Register connection
            RegisterConnection(request.SessionId, request.Nickname);

            // Notify others
            var player = response.Session.GetPlayer(request.Nickname);
            if (player != null)
            {
                // Log all registered connections for this session
                lock (_lock)
                {
                    var sessionConnections = _connections
                        .Where(c => c.Value.SessionId == request.SessionId)
                        .Select(c => $"{c.Value.Nickname}={c.Key}")
                        .ToList();
                    _logger.LogInformation(
                        ">>> Connections in session {SessionId}: [{Connections}]",
                        request.SessionId, string.Join(", ", sessionConnections));
                }

                _logger.LogInformation(
                    ">>> BROADCASTING PlayerJoined to group {Group} (excluding sender {ConnectionId})",
                    groupName, Context.ConnectionId);
                await Clients.OthersInGroup(groupName).PlayerJoined(player);
            }

            _logger.LogInformation(
                "Player joined: {Nickname} -> Session={SessionId}",
                request.Nickname, request.SessionId);
        }

        return response;
    }

    public async Task LeaveGame(string sessionId, string nickname)
    {
        var session = await _gameService.LeaveGameAsync(sessionId, nickname);

        var groupName = GetGroupName(sessionId);

        // Remove from group
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);

        // Remove connection registration
        lock (_lock)
        {
            _connections.Remove(Context.ConnectionId);
        }

        // Notify others
        if (session != null)
        {
            await Clients.Group(groupName).PlayerLeft(nickname);
        }
        else
        {
            // Session was deleted (creator left)
            await Clients.Group(groupName).SessionEnded();
        }
    }

    public async Task<List<OpenGameInfo>> GetOpenGames()
    {
        return await _gameService.GetOpenGamesAsync();
    }

    #endregion

    #region Game Operations

    public async Task StartGame(string sessionId)
    {
        // Get nickname from connection
        var nickname = GetNicknameFromConnection();
        if (nickname == null)
        {
            await Clients.Caller.Error("Not connected to a game");
            return;
        }

        var result = await _gameService.StartGameAsync(sessionId, nickname);

        if (result == null)
        {
            await Clients.Caller.Error("Cannot start game");
            return;
        }

        var (session, payloads) = result.Value;
        var groupName = GetGroupName(sessionId);

        // Send personalized payloads to each player
        foreach (var (playerNickname, payload) in payloads)
        {
            var playerConnectionId = GetConnectionIdForPlayer(sessionId, playerNickname);
            if (playerConnectionId != null)
            {
                await Clients.Client(playerConnectionId).GameStarted(payload);
            }
        }

        // Notify everyone whose turn it is
        var game = session.CurrentGame;
        if (game != null && game.CurrentPlayerNickname != null)
        {
            await Clients.Group(groupName).TurnChanged(
                game.CurrentPlayerNickname,
                game.CurrentRound,
                session.Settings.NumberOfRounds);

            // Trigger AI turn if first player is AI
            await _aiOrchestrator.ProcessAITurnIfNeededAsync(sessionId, async (msg) =>
            {
                await Clients.Group(groupName).WordSubmitted(msg);
                // Check if we need to broadcast turn change or voting
                var s = await _gameService.GetSessionAsync(sessionId);
                var g = s?.CurrentGame;
                if (g != null)
                {
                    if (g.Status == GameStatus.Voting)
                    {
                        await Clients.Group(groupName).VotingStarted();
                        await ProcessAIVotingAsync(sessionId, groupName);
                    }
                    else if (g.CurrentPlayerNickname != null)
                    {
                        await Clients.Group(groupName).TurnChanged(g.CurrentPlayerNickname, g.CurrentRound, s!.Settings.NumberOfRounds);
                    }
                }
            });
        }

        _logger.LogInformation("Game started: Session={SessionId}", sessionId);
    }

    public async Task<WordValidationResponse> SubmitWord(SubmitWordRequest request)
    {
        var result = await _gameService.SubmitWordAsync(request);

        if (result == null)
        {
            return WordValidationResponse.Invalid("Cannot submit word - not your turn or game not active");
        }

        var (session, message) = result.Value;
        var groupName = GetGroupName(request.SessionId);

        if (message.IsValid)
        {
            // Broadcast to ALL including caller - server is single source of truth
            await Clients.Group(groupName).WordSubmitted(message);

            var game = session.CurrentGame;
            if (game != null)
            {
                if (game.Status == GameStatus.Voting)
                {
                    // Rounds complete, start voting
                    await Clients.Group(groupName).VotingStarted();

                    // Trigger AI voting
                    await ProcessAIVotingAsync(request.SessionId, groupName);
                }
                else if (game.CurrentPlayerNickname != null)
                {
                    // Next turn - broadcast to all
                    await Clients.Group(groupName).TurnChanged(
                        game.CurrentPlayerNickname,
                        game.CurrentRound,
                        session.Settings.NumberOfRounds);

                    // Trigger AI turn if next player is AI
                    await _aiOrchestrator.ProcessAITurnIfNeededAsync(request.SessionId, async (msg) =>
                    {
                        await Clients.Group(groupName).WordSubmitted(msg);
                        // Check for turn change or voting after AI submits
                        var s = await _gameService.GetSessionAsync(request.SessionId);
                        var g = s?.CurrentGame;
                        if (g != null)
                        {
                            if (g.Status == GameStatus.Voting)
                            {
                                await Clients.Group(groupName).VotingStarted();
                                await ProcessAIVotingAsync(request.SessionId, groupName);
                            }
                            else if (g.CurrentPlayerNickname != null)
                            {
                                await Clients.Group(groupName).TurnChanged(g.CurrentPlayerNickname, g.CurrentRound, s!.Settings.NumberOfRounds);
                            }
                        }
                    });
                }
            }
        }
        else
        {
            // Only notify the submitter that word was rejected
            await Clients.Caller.WordRejected(message.Word, message.Explanation);
        }

        return new WordValidationResponse
        {
            IsValid = message.IsValid,
            Explanation = message.Explanation
        };
    }

    public async Task EndRoundsAndVote(string sessionId)
    {
        var nickname = GetNicknameFromConnection();
        if (nickname == null)
        {
            await Clients.Caller.Error("Not connected to a game");
            return;
        }

        var session = await _gameService.GetSessionAsync(sessionId);
        if (session == null)
        {
            await Clients.Caller.Error("Session not found");
            return;
        }

        // Only creator can end rounds
        if (session.CreatorNickname != nickname)
        {
            await Clients.Caller.Error("Only the creator can end the game");
            return;
        }

        var game = session.CurrentGame;
        if (game == null || game.Status != GameStatus.Playing)
        {
            await Clients.Caller.Error("Game is not in playing state");
            return;
        }

        // Update game status to voting
        game.Status = GameStatus.Voting;
        session.Status = GameStatus.Voting;
        await _gameService.UpdateSessionAsync(session);

        var groupName = GetGroupName(sessionId);
        await Clients.Group(groupName).VotingStarted();

        // Trigger AI voting
        await ProcessAIVotingAsync(sessionId, groupName);

        _logger.LogInformation("Creator {Nickname} ended rounds and started voting in session {SessionId}",
            nickname, sessionId);
    }

    #endregion

    #region Voting Operations

    public async Task Vote(VoteRequest request)
    {
        var result = await _gameService.VoteAsync(request);

        if (result == null)
        {
            await Clients.Caller.Error("Cannot vote");
            return;
        }

        var (session, vote, allVoted) = result.Value;
        var groupName = GetGroupName(request.SessionId);

        // Broadcast vote to everyone
        await Clients.Group(groupName).VoteReceived(vote);

        if (allVoted)
        {
            // Calculate result
            var voteResult = await _gameService.CalculateVoteResultAsync(request.SessionId);

            if (voteResult != null)
            {
                var (_, mostVoted, voteCount, isImpostor) = voteResult.Value;

                if (isImpostor)
                {
                    // Impostor was caught - they must guess the word
                    var game = session.CurrentGame;
                    if (game != null)
                    {
                        game.Status = GameStatus.GuessWord;
                        session.Status = GameStatus.GuessWord;
                        // Save the status change so GuessWordAsync can read it
                        await _gameService.UpdateSessionAsync(session);
                    }

                    await Clients.Group(groupName).ImpostorMustGuess(mostVoted);

                    // Trigger AI guess if impostor is AI
                    await ProcessAIGuessAsync(request.SessionId, groupName);
                }
                else
                {
                    // Impostor was not caught - they win
                    await Clients.Group(groupName).ImpostorNotCaught(mostVoted);

                    // End game with impostor winning
                    await EndGameWithImpostorWin(session, mostVoted, voteCount, groupName);
                }
            }
        }
    }

    public async Task<GuessWordResponse> GuessWord(GuessWordRequest request)
    {
        var result = await _gameService.GuessWordAsync(request);

        if (result == null)
        {
            return GuessWordResponse.Incorrect("", request.GuessedWord);
        }

        var (session, endResult) = result.Value;
        var groupName = GetGroupName(request.SessionId);

        // Broadcast game ended
        await Clients.Group(groupName).GameEnded(endResult);

        return endResult.ImpostorGuessedCorrectly == true
            ? GuessWordResponse.Correct(endResult.SecretWord, request.GuessedWord)
            : GuessWordResponse.Incorrect(endResult.SecretWord, request.GuessedWord);
    }

    private async Task EndGameWithImpostorWin(Session session, string mostVoted, int voteCount, string groupName)
    {
        var game = session.CurrentGame;
        if (game == null) return;

        game.Winner = "impostor";
        game.Status = GameStatus.Finished;
        game.EndedAt = DateTime.UtcNow;

        var result = GameEndedResponse.ImpostorWonByNotBeingCaught(
            game.ImpostorNickname!,
            game.SecretWord!,
            game.HintWord,
            mostVoted,
            voteCount,
            session.Players);

        await Clients.Group(groupName).GameEnded(result);
    }

    #endregion

    #region Session Operations

    public async Task StartNewGame(string sessionId)
    {
        var nickname = GetNicknameFromConnection();
        if (nickname == null) return;

        // Create new game in session
        var session = await _gameService.StartNewGameAsync(sessionId, nickname);
        if (session == null) return;

        var groupName = GetGroupName(sessionId);

        // Notify all players about the new game
        await Clients.Group(groupName).NewGameCreated(session.CurrentGameId ?? "");

        // Automatically start the new game (same logic as StartGame)
        var result = await _gameService.StartGameAsync(sessionId, nickname);
        if (result == null)
        {
            _logger.LogWarning("Failed to auto-start new game in session {SessionId}", sessionId);
            return;
        }

        var (updatedSession, payloads) = result.Value;

        // Send personalized payloads to each player
        foreach (var (playerNickname, payload) in payloads)
        {
            var playerConnectionId = GetConnectionIdForPlayer(sessionId, playerNickname);
            if (playerConnectionId != null)
            {
                await Clients.Client(playerConnectionId).GameStarted(payload);
            }
        }

        // Notify everyone whose turn it is
        var game = updatedSession.CurrentGame;
        if (game != null && game.CurrentPlayerNickname != null)
        {
            await Clients.Group(groupName).TurnChanged(
                game.CurrentPlayerNickname,
                game.CurrentRound,
                updatedSession.Settings.NumberOfRounds);

            // Trigger AI turn if first player is AI
            await _aiOrchestrator.ProcessAITurnIfNeededAsync(sessionId, async (msg) =>
            {
                await Clients.Group(groupName).WordSubmitted(msg);
                var s = await _gameService.GetSessionAsync(sessionId);
                var g = s?.CurrentGame;
                if (g != null)
                {
                    if (g.Status == GameStatus.Voting)
                    {
                        await Clients.Group(groupName).VotingStarted();
                        await ProcessAIVotingAsync(sessionId, groupName);
                    }
                    else if (g.CurrentPlayerNickname != null)
                    {
                        await Clients.Group(groupName).TurnChanged(g.CurrentPlayerNickname, g.CurrentRound, s!.Settings.NumberOfRounds);
                    }
                }
            });
        }

        _logger.LogInformation("New game auto-started in session {SessionId}", sessionId);
    }

    public async Task EndSession(string sessionId)
    {
        var nickname = GetNicknameFromConnection();
        if (nickname == null) return;

        await _gameService.EndSessionAsync(sessionId, nickname);

        var groupName = GetGroupName(sessionId);
        await Clients.Group(groupName).SessionEnded();
    }

    public async Task<Session?> Reconnect(string sessionId, string gameId, string nickname)
    {
        var session = await _gameService.ReconnectAsync(sessionId, gameId, nickname);

        if (session != null)
        {
            var groupName = GetGroupName(sessionId);

            // Rejoin group
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Register connection
            RegisterConnection(sessionId, nickname);

            // Notify others
            await Clients.OthersInGroup(groupName).PlayerReconnected(nickname);

            // Send full state to reconnecting player
            await Clients.Caller.SyncState(session);
        }

        return session;
    }

    #endregion

    #region AI Players

    public async Task<Player?> AddAIPlayer(string sessionId, AIDifficulty difficulty)
    {
        var nickname = GetNicknameFromConnection();
        if (nickname == null)
        {
            await Clients.Caller.Error("Not connected to a game");
            return null;
        }

        // Verify requester is the creator
        var session = await _gameService.GetSessionAsync(sessionId);
        if (session == null || session.CreatorNickname != nickname)
        {
            await Clients.Caller.Error("Only the creator can add AI players");
            return null;
        }

        var aiPlayer = await _gameService.AddAIPlayerAsync(sessionId, difficulty);
        if (aiPlayer == null)
        {
            await Clients.Caller.Error("Cannot add AI player");
            return null;
        }

        var groupName = GetGroupName(sessionId);
        await Clients.Group(groupName).AIPlayerAdded(aiPlayer);

        _logger.LogInformation("AI player {Nickname} added to session {SessionId}", aiPlayer.Nickname, sessionId);

        return aiPlayer;
    }

    public async Task<bool> RemoveAIPlayer(string sessionId, string aiNickname)
    {
        var nickname = GetNicknameFromConnection();
        if (nickname == null)
        {
            await Clients.Caller.Error("Not connected to a game");
            return false;
        }

        // Verify requester is the creator
        var session = await _gameService.GetSessionAsync(sessionId);
        if (session == null || session.CreatorNickname != nickname)
        {
            await Clients.Caller.Error("Only the creator can remove AI players");
            return false;
        }

        var result = await _gameService.RemoveAIPlayerAsync(sessionId, aiNickname);
        if (!result)
        {
            await Clients.Caller.Error("Cannot remove AI player");
            return false;
        }

        var groupName = GetGroupName(sessionId);
        await Clients.Group(groupName).AIPlayerRemoved(aiNickname);

        _logger.LogInformation("AI player {Nickname} removed from session {SessionId}", aiNickname, sessionId);

        return true;
    }

    #endregion

    #region Helpers

    private string GetBaseUrl()
    {
        var request = Context.GetHttpContext()?.Request;
        if (request == null) return "";

        return $"{request.Scheme}://{request.Host}";
    }

    private string? GetNicknameFromConnection()
    {
        lock (_lock)
        {
            if (_connections.TryGetValue(Context.ConnectionId, out var info))
            {
                return info.Nickname;
            }
        }
        return null;
    }

    private string? GetConnectionIdForPlayer(string sessionId, string nickname)
    {
        lock (_lock)
        {
            foreach (var (connId, info) in _connections)
            {
                if (info.SessionId == sessionId && info.Nickname == nickname)
                {
                    return connId;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Processes AI voting and handles the result if all votes are in.
    /// </summary>
    private async Task ProcessAIVotingAsync(string sessionId, string groupName)
    {
        await _aiOrchestrator.ProcessAIVotesAsync(sessionId, async (vote) =>
        {
            await Clients.Group(groupName).VoteReceived(vote);
        });

        // Check if all votes are in after AI voting
        var session = await _gameService.GetSessionAsync(sessionId);
        var game = session?.CurrentGame;
        if (game == null) return;

        var allPlayers = session!.Players.Count;
        var votesIn = game.Votes.Count;

        if (votesIn >= allPlayers)
        {
            // Calculate result
            var voteResult = await _gameService.CalculateVoteResultAsync(sessionId);

            if (voteResult != null)
            {
                var (_, mostVoted, voteCount, isImpostor) = voteResult.Value;

                if (isImpostor)
                {
                    // Impostor was caught - they must guess the word
                    game.Status = GameStatus.GuessWord;
                    session.Status = GameStatus.GuessWord;
                    await _gameService.UpdateSessionAsync(session);

                    await Clients.Group(groupName).ImpostorMustGuess(mostVoted);

                    // Process AI guess if impostor is AI
                    await ProcessAIGuessAsync(sessionId, groupName);
                }
                else
                {
                    // Impostor was not caught - they win
                    await Clients.Group(groupName).ImpostorNotCaught(mostVoted);
                    await EndGameWithImpostorWin(session, mostVoted, voteCount, groupName);
                }
            }
        }
    }

    /// <summary>
    /// Processes AI impostor's word guess if needed.
    /// </summary>
    private async Task ProcessAIGuessAsync(string sessionId, string groupName)
    {
        var guess = await _aiOrchestrator.ProcessAIGuessIfNeededAsync(sessionId);
        if (guess == null) return;

        // Get session to submit guess
        var session = await _gameService.GetSessionAsync(sessionId);
        var game = session?.CurrentGame;
        if (game == null || game.ImpostorNickname == null) return;

        var request = new GuessWordRequest
        {
            SessionId = sessionId,
            GameId = game.GameId,
            Nickname = game.ImpostorNickname,
            GuessedWord = guess
        };

        var result = await _gameService.GuessWordAsync(request);
        if (result != null)
        {
            await Clients.Group(groupName).GameEnded(result.Value.Result);
        }
    }

    #endregion
}
