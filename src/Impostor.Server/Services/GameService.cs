using Impostor.Shared.Constants;
using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Core game logic implementation.
/// </summary>
public class GameService : IGameService
{
    private readonly IStorageService _storage;
    private readonly IOpenAIService _openAI;
    private readonly ILogger<GameService> _logger;
    private static readonly Random _random = new();

    public GameService(
        IStorageService storage,
        IOpenAIService openAI,
        ILogger<GameService> logger)
    {
        _storage = storage;
        _openAI = openAI;
        _logger = logger;
    }

    #region Session Management

    public async Task<CreateGameResponse> CreateGameAsync(CreateGameRequest request, string baseUrl)
    {
        // Validate nickname
        if (string.IsNullOrWhiteSpace(request.Nickname) ||
            request.Nickname.Length < GameRules.MinNicknameLength ||
            request.Nickname.Length > GameRules.MaxNicknameLength)
        {
            return CreateGameResponse.Failed($"Nickname must be {GameRules.MinNicknameLength}-{GameRules.MaxNicknameLength} characters");
        }

        // Validate settings
        if (request.Settings.Categories.Count < Categories.MinSelection)
        {
            return CreateGameResponse.Failed($"Select at least {Categories.MinSelection} category");
        }

        // Create session
        var session = new Session
        {
            CreatorNickname = request.Nickname,
            Settings = request.Settings,
            Status = GameStatus.Waiting
        };

        // Add creator as first player
        session.Players.Add(new Player
        {
            Nickname = request.Nickname,
            IsCreator = true,
            IsConnected = true
        });

        // Create first game
        var game = new Game
        {
            Status = GameStatus.Waiting
        };
        session.Games.Add(game);
        session.CurrentGameId = game.GameId;

        // Save to storage
        await _storage.CreateSessionAsync(session);

        // Add to lobby
        await _storage.AddOpenGameAsync(
            session.SessionId,
            game.GameId,
            request.Nickname,
            request.Settings.MaxPlayers,
            request.Settings.Categories,
            request.Settings.Language);

        // Build share URL
        var shareUrl = $"{baseUrl}/game/{session.SessionId}/{game.GameId}?join=1";

        _logger.LogInformation("Created session {SessionId} by {Nickname}", session.SessionId, request.Nickname);

        return CreateGameResponse.Succeeded(session, shareUrl);
    }

    public async Task<JoinGameResponse> JoinGameAsync(JoinGameRequest request)
    {
        _logger.LogInformation(
            ">>> JoinGameAsync: SessionId={SessionId}, GameId={GameId}, Nickname={Nickname}",
            request.SessionId, request.GameId, request.Nickname);

        var session = await _storage.GetSessionAsync(request.SessionId);

        if (session == null)
        {
            _logger.LogWarning(">>> JoinGameAsync: Session not found: {SessionId}", request.SessionId);
            return JoinGameResponse.Failed("Game not found");
        }

        _logger.LogInformation(
            ">>> JoinGameAsync: Found session. Status={Status}, Players=[{Players}], CanJoin={CanJoin}",
            session.Status,
            string.Join(", ", session.Players.Select(p => p.Nickname)),
            session.CanJoin);

        if (!session.CanJoin)
        {
            if (session.Status != GameStatus.Waiting)
                return JoinGameResponse.Failed("Game has already started");
            return JoinGameResponse.Failed("Game is full");
        }

        // Validate nickname
        if (string.IsNullOrWhiteSpace(request.Nickname) ||
            request.Nickname.Length < GameRules.MinNicknameLength ||
            request.Nickname.Length > GameRules.MaxNicknameLength)
        {
            return JoinGameResponse.Failed($"Nickname must be {GameRules.MinNicknameLength}-{GameRules.MaxNicknameLength} characters");
        }

        if (session.IsNicknameTaken(request.Nickname))
        {
            _logger.LogWarning(">>> JoinGameAsync: Nickname already taken: {Nickname}", request.Nickname);
            return JoinGameResponse.Failed("Nickname is already taken");
        }

        // Add player
        session.Players.Add(new Player
        {
            Nickname = request.Nickname,
            IsCreator = false,
            IsConnected = true
        });

        await _storage.UpdateSessionAsync(session);

        // Update lobby
        await _storage.UpdateOpenGamePlayerCountAsync(
            session.CurrentGameId ?? "",
            session.Players.Count);

        _logger.LogInformation(
            ">>> JoinGameAsync: Player {Nickname} joined. Players now: [{Players}]",
            request.Nickname,
            string.Join(", ", session.Players.Select(p => p.Nickname)));

        return JoinGameResponse.Succeeded(session);
    }

    public async Task<Session?> LeaveGameAsync(string sessionId, string nickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        var player = session.GetPlayer(nickname);
        if (player == null) return session;

        session.Players.Remove(player);

        // If creator leaves and game hasn't started, delete session
        if (player.IsCreator && session.Status == GameStatus.Waiting)
        {
            await _storage.RemoveOpenGameAsync(session.CurrentGameId ?? "");
            await _storage.DeleteSessionAsync(sessionId);
            return null;
        }

        await _storage.UpdateSessionAsync(session);

        // Update lobby
        if (session.Status == GameStatus.Waiting)
        {
            await _storage.UpdateOpenGamePlayerCountAsync(
                session.CurrentGameId ?? "",
                session.Players.Count);
        }

        _logger.LogInformation("Player {Nickname} left session {SessionId}", nickname, sessionId);

        return session;
    }

    public async Task<Session?> GetSessionAsync(string sessionId)
    {
        return await _storage.GetSessionAsync(sessionId);
    }

    public async Task<Session?> ReconnectAsync(string sessionId, string gameId, string nickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        var player = session.GetPlayer(nickname);
        if (player == null) return null;

        player.IsConnected = true;
        player.LastSeenAt = DateTime.UtcNow;

        await _storage.UpdateSessionAsync(session);

        _logger.LogInformation("Player {Nickname} reconnected to session {SessionId}", nickname, sessionId);

        return session;
    }

    public async Task<List<OpenGameInfo>> GetOpenGamesAsync()
    {
        return await _storage.GetOpenGamesAsync();
    }

    #endregion

    #region Game Flow

    public async Task<(Session Session, Dictionary<string, GameStartedPayload> PlayerPayloads)?> StartGameAsync(
        string sessionId,
        string requestingNickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        // Validate
        if (session.CreatorNickname != requestingNickname)
        {
            _logger.LogWarning("Non-creator {Nickname} tried to start game", requestingNickname);
            return null;
        }

        if (!session.CanStart)
        {
            _logger.LogWarning("Cannot start game - not enough players or wrong status");
            return null;
        }

        var game = session.CurrentGame;
        if (game == null) return null;

        // Select impostor randomly
        var impostorIndex = _random.Next(session.Players.Count);
        var impostorNickname = session.Players[impostorIndex].Nickname;
        game.ImpostorNickname = impostorNickname;

        // Generate word
        game.SecretWord = await _openAI.GenerateWordAsync(
            session.Settings.Categories,
            session.Settings.Language);

        // Generate hint if enabled
        if (session.Settings.ImpostorSeesHint)
        {
            game.HintWord = await _openAI.GenerateHintWordAsync(
                game.SecretWord,
                session.Settings.Language);
        }

        // Create turn order
        var playerNames = session.Players.Select(p => p.Nickname).ToList();
        game.TurnOrder = ShuffleTurnOrder(playerNames, impostorNickname, session.Settings.ImpostorCanBeFirst);

        // Update status
        game.Status = GameStatus.Playing;
        game.StartedAt = DateTime.UtcNow;
        session.Status = GameStatus.Playing;

        await _storage.UpdateSessionAsync(session);

        // Remove from lobby
        await _storage.RemoveOpenGameAsync(game.GameId);

        // Create payloads for each player
        var payloads = new Dictionary<string, GameStartedPayload>();

        foreach (var player in session.Players)
        {
            var isImpostor = player.Nickname == impostorNickname;

            payloads[player.Nickname] = isImpostor
                ? GameStartedPayload.ForImpostor(
                    game.HintWord,
                    game.TurnOrder,
                    session.Settings.NumberOfRounds,
                    session.Settings.IsInfinite,
                    session.Settings.Language)
                : GameStartedPayload.ForPlayer(
                    game.SecretWord,
                    game.TurnOrder,
                    session.Settings.NumberOfRounds,
                    session.Settings.IsInfinite,
                    session.Settings.Language);
        }

        _logger.LogInformation(
            "Game started in session {SessionId}. Impostor: {Impostor}, Word: {Word}",
            sessionId, impostorNickname, game.SecretWord);

        return (session, payloads);
    }

    public async Task<(Session Session, ChatMessage Message)?> SubmitWordAsync(SubmitWordRequest request)
    {
        var session = await _storage.GetSessionAsync(request.SessionId);

        if (session == null) return null;

        var game = session.CurrentGame;
        if (game == null || game.Status != GameStatus.Playing) return null;

        // Verify it's this player's turn
        if (game.CurrentPlayerNickname != request.Nickname)
        {
            _logger.LogWarning("Player {Nickname} tried to submit out of turn", request.Nickname);
            return null;
        }

        // Check if current player is the impostor
        var isImpostor = request.Nickname == game.ImpostorNickname;

        // Skip OpenAI validation for impostor - they can write anything
        // This makes the game more challenging as impostor's words aren't validated
        WordValidationResponse validation;
        if (isImpostor)
        {
            // Impostor's words are always accepted without validation
            validation = WordValidationResponse.Valid("Word accepted");
            _logger.LogInformation("Impostor {Nickname} submitted word '{Word}' - skipping validation",
                request.Nickname, request.Word);
        }
        else
        {
            // Validate word with OpenAI for regular players
            validation = await _openAI.ValidateWordAsync(
                game.SecretWord ?? "",
                request.Word,
                session.Settings.Language);
        }

        // Create chat message
        var message = new ChatMessage
        {
            Nickname = request.Nickname,
            Word = request.Word,
            IsValid = validation.IsValid,
            Explanation = isImpostor ? "" : validation.Explanation  // Don't show explanation for impostor
        };

        // Only add valid words to chat and advance turn
        if (validation.IsValid)
        {
            game.Chat.Add(message);

            var roundComplete = game.AdvanceTurn();

            // Check if game should end (all rounds complete)
            if (!session.Settings.IsInfinite &&
                game.CurrentRound > session.Settings.NumberOfRounds)
            {
                game.Status = GameStatus.Voting;
                session.Status = GameStatus.Voting;
            }
        }

        await _storage.UpdateSessionAsync(session);

        return (session, message);
    }

    #endregion

    #region Voting

    public async Task<(Session Session, Vote Vote, bool AllVoted)?> VoteAsync(VoteRequest request)
    {
        var session = await _storage.GetSessionAsync(request.SessionId);

        if (session == null) return null;

        var game = session.CurrentGame;
        if (game == null || game.Status != GameStatus.Voting) return null;

        // Check if player already voted
        if (game.Votes.Any(v => v.VoterNickname == request.VoterNickname))
        {
            _logger.LogWarning("Player {Nickname} already voted", request.VoterNickname);
            return null;
        }

        var vote = new Vote
        {
            VoterNickname = request.VoterNickname,
            VotedForNickname = request.VotedForNickname
        };

        game.Votes.Add(vote);

        await _storage.UpdateSessionAsync(session);

        // Check if all players have voted
        var allVoted = game.Votes.Count >= session.Players.Count;

        _logger.LogInformation(
            "Player {Voter} voted for {VotedFor}. Total votes: {Count}/{Total}",
            request.VoterNickname, request.VotedForNickname, game.Votes.Count, session.Players.Count);

        return (session, vote, allVoted);
    }

    public async Task<(Session Session, string MostVotedPlayer, int VoteCount, bool IsImpostor)?> CalculateVoteResultAsync(
        string sessionId)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        var game = session.CurrentGame;
        if (game == null) return null;

        // Count votes (excluding impostor's vote)
        var validVotesList = game.Votes
            .Where(v => v.VoterNickname != game.ImpostorNickname)
            .ToList();

        var totalValidVoters = validVotesList.Count;

        var voteGroups = validVotesList
            .GroupBy(v => v.VotedForNickname)
            .Select(g => new { Player = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        if (!voteGroups.Any())
        {
            // No valid votes - impostor wins
            return (session, "", 0, false);
        }

        var topVoted = voteGroups.First();

        // Impostor is caught ONLY if ALL non-impostor players vote for the impostor (unanimity)
        // If even one vote goes to someone else, the impostor wins
        var isUnanimous = voteGroups.Count == 1 && topVoted.Count == totalValidVoters;
        var impostorCaught = topVoted.Player == game.ImpostorNickname && isUnanimous;

        _logger.LogInformation(
            "Vote result: TopVoted={TopVoted} ({Count}/{Total}), IsUnanimous={IsUnanimous}, ImpostorCaught={Caught}",
            topVoted.Player, topVoted.Count, totalValidVoters, isUnanimous, impostorCaught);

        return (session, topVoted.Player, topVoted.Count, impostorCaught);
    }

    public async Task<(Session Session, GameEndedResponse Result)?> GuessWordAsync(GuessWordRequest request)
    {
        var session = await _storage.GetSessionAsync(request.SessionId);

        if (session == null) return null;

        var game = session.CurrentGame;
        if (game == null || game.Status != GameStatus.GuessWord) return null;

        // Verify it's the impostor guessing
        if (request.Nickname != game.ImpostorNickname)
        {
            _logger.LogWarning("Non-impostor {Nickname} tried to guess word", request.Nickname);
            return null;
        }

        game.ImpostorGuess = request.GuessedWord?.Trim();
        game.ImpostorGuessedCorrectly = string.Equals(
            request.GuessedWord?.Trim(),
            game.SecretWord?.Trim(),
            StringComparison.OrdinalIgnoreCase);

        // Determine winner and update stats
        GameEndedResponse result;

        if (game.ImpostorGuessedCorrectly == true)
        {
            game.Winner = "impostor";
            UpdatePlayerStats(session, game.ImpostorNickname!, true);

            result = GameEndedResponse.ImpostorWonByGuessing(
                game.ImpostorNickname!,
                game.SecretWord!,
                game.HintWord,
                request.GuessedWord ?? "",
                session.Players);
        }
        else
        {
            game.Winner = "players";
            UpdatePlayerStats(session, game.ImpostorNickname!, false);

            result = GameEndedResponse.PlayersWon(
                game.ImpostorNickname!,
                game.SecretWord!,
                game.HintWord,
                request.GuessedWord,
                session.Players);
        }

        game.Status = GameStatus.Finished;
        game.EndedAt = DateTime.UtcNow;
        session.Status = GameStatus.Finished;

        await _storage.UpdateSessionAsync(session);

        _logger.LogInformation(
            "Game ended in session {SessionId}. Winner: {Winner}",
            request.SessionId, game.Winner);

        return (session, result);
    }

    #endregion

    #region Session Control

    public async Task<Session?> StartNewGameAsync(string sessionId, string requestingNickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        if (session.CreatorNickname != requestingNickname)
        {
            _logger.LogWarning("Non-creator tried to start new game");
            return null;
        }

        // Mark the current game as finished
        var currentGame = session.CurrentGame;
        if (currentGame != null)
        {
            currentGame.Status = GameStatus.Finished;
        }

        // Create new game
        var game = new Game
        {
            Status = GameStatus.Waiting
        };
        session.Games.Add(game);
        session.CurrentGameId = game.GameId;
        session.Status = GameStatus.Waiting;

        await _storage.UpdateSessionAsync(session);

        _logger.LogInformation("New game created in session {SessionId}, previous game marked as Finished", sessionId);

        return session;
    }

    public async Task EndSessionAsync(string sessionId, string requestingNickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return;

        if (session.CreatorNickname != requestingNickname)
        {
            _logger.LogWarning("Non-creator tried to end session");
            return;
        }

        // Remove from lobby if there
        if (session.CurrentGameId != null)
        {
            await _storage.RemoveOpenGameAsync(session.CurrentGameId);
        }

        // Delete session
        await _storage.DeleteSessionAsync(sessionId);

        _logger.LogInformation("Session {SessionId} ended by {Nickname}", sessionId, requestingNickname);
    }

    public async Task<Session?> UpdatePlayerConnectionAsync(string sessionId, string nickname, bool isConnected)
    {
        var session = await _storage.GetSessionAsync(sessionId);

        if (session == null) return null;

        var player = session.GetPlayer(nickname);
        if (player == null) return session;

        player.IsConnected = isConnected;
        player.LastSeenAt = DateTime.UtcNow;

        await _storage.UpdateSessionAsync(session);

        return session;
    }

    public async Task<Session> UpdateSessionAsync(Session session)
    {
        return await _storage.UpdateSessionAsync(session);
    }

    #endregion

    #region Private Helpers

    private List<string> ShuffleTurnOrder(List<string> players, string impostor, bool impostorCanBeFirst)
    {
        var shuffled = players.OrderBy(_ => _random.Next()).ToList();

        // If impostor can't be first and they are, swap with second player
        if (!impostorCanBeFirst && shuffled.First() == impostor && shuffled.Count > 1)
        {
            (shuffled[0], shuffled[1]) = (shuffled[1], shuffled[0]);
        }

        return shuffled;
    }

    private void UpdatePlayerStats(Session session, string impostorNickname, bool impostorWon)
    {
        foreach (var player in session.Players)
        {
            var isImpostor = player.Nickname == impostorNickname;

            if ((isImpostor && impostorWon) || (!isImpostor && !impostorWon))
            {
                player.Wins++;
            }
            else
            {
                player.Losses++;
            }
        }
    }

    #endregion

    #region AI Players

    public async Task<Player?> AddAIPlayerAsync(string sessionId, AIDifficulty difficulty)
    {
        var session = await _storage.GetSessionAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("AddAIPlayer: Session {SessionId} not found", sessionId);
            return null;
        }

        // Only allow in waiting state
        if (session.Status != GameStatus.Waiting)
        {
            _logger.LogWarning("AddAIPlayer: Session {SessionId} is not in waiting state", sessionId);
            return null;
        }

        // Check max players
        if (session.Players.Count >= session.Settings.MaxPlayers)
        {
            _logger.LogWarning("AddAIPlayer: Session {SessionId} is full", sessionId);
            return null;
        }

        // Generate unique AI name
        var aiName = GenerateAIName(session.Players);

        var aiPlayer = new Player
        {
            Nickname = aiName,
            IsCreator = false,
            IsConnected = true, // AI is always "connected"
            IsAI = true,
            Difficulty = difficulty,
            JoinedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow
        };

        session.Players.Add(aiPlayer);
        await _storage.UpdateSessionAsync(session);

        _logger.LogInformation(
            "Added AI player {Nickname} ({Difficulty}) to session {SessionId}",
            aiName, difficulty, sessionId);

        return aiPlayer;
    }

    public async Task<bool> RemoveAIPlayerAsync(string sessionId, string nickname)
    {
        var session = await _storage.GetSessionAsync(sessionId);
        if (session == null)
        {
            _logger.LogWarning("RemoveAIPlayer: Session {SessionId} not found", sessionId);
            return false;
        }

        // Only allow in waiting state
        if (session.Status != GameStatus.Waiting)
        {
            _logger.LogWarning("RemoveAIPlayer: Session {SessionId} is not in waiting state", sessionId);
            return false;
        }

        var aiPlayer = session.Players.FirstOrDefault(p => p.Nickname == nickname && p.IsAI);
        if (aiPlayer == null)
        {
            _logger.LogWarning("RemoveAIPlayer: AI player {Nickname} not found in session {SessionId}", nickname, sessionId);
            return false;
        }

        session.Players.Remove(aiPlayer);
        await _storage.UpdateSessionAsync(session);

        _logger.LogInformation(
            "Removed AI player {Nickname} from session {SessionId}",
            nickname, sessionId);

        return true;
    }

    private static readonly string[] AINamePrefixes = { "Bot", "AI", "Robo", "Cyber" };

    private string GenerateAIName(List<Player> existingPlayers)
    {
        var existingNames = existingPlayers.Select(p => p.Nickname).ToHashSet();

        for (int i = 1; i <= 99; i++)
        {
            var prefix = AINamePrefixes[_random.Next(AINamePrefixes.Length)];
            var name = $"{prefix}_{i}";

            if (!existingNames.Contains(name))
            {
                return name;
            }
        }

        // Fallback with timestamp
        return $"Bot_{DateTime.UtcNow.Ticks % 10000}";
    }

    #endregion
}
