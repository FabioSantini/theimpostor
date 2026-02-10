using Impostor.Shared.DTOs.Requests;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Orchestrates AI player actions - coordinates between AIPlayerService and GameService.
/// This keeps AI logic separate from core game logic for easy removal.
/// </summary>
public class AIOrchestrator : IAIOrchestrator
{
    private readonly IGameService _gameService;
    private readonly IAIPlayerService _aiPlayerService;
    private readonly ILogger<AIOrchestrator> _logger;

    // Delay before AI actions to feel more natural (ms)
    private const int AI_ACTION_DELAY_MIN = 1500;
    private const int AI_ACTION_DELAY_MAX = 3000;
    private static readonly Random _random = new();

    public AIOrchestrator(
        IGameService gameService,
        IAIPlayerService aiPlayerService,
        ILogger<AIOrchestrator> logger)
    {
        _gameService = gameService;
        _aiPlayerService = aiPlayerService;
        _logger = logger;
    }

    public async Task<bool> ProcessAITurnIfNeededAsync(
        string sessionId,
        Func<ChatMessage, Task> broadcastCallback)
    {
        var session = await _gameService.GetSessionAsync(sessionId);
        if (session?.CurrentGame == null) return false;

        var game = session.CurrentGame;
        if (game.Status != GameStatus.Playing) return false;

        var currentPlayerNickname = game.CurrentPlayerNickname;
        if (currentPlayerNickname == null) return false;

        var currentPlayer = session.Players.FirstOrDefault(p => p.Nickname == currentPlayerNickname);
        if (currentPlayer == null || !currentPlayer.IsAI) return false;

        _logger.LogInformation("AI {Nickname} is taking turn", currentPlayerNickname);

        // Add natural delay
        await Task.Delay(_random.Next(AI_ACTION_DELAY_MIN, AI_ACTION_DELAY_MAX));

        // Determine if AI is impostor
        var isImpostor = game.ImpostorNickname == currentPlayerNickname;
        var secretWord = isImpostor ? null : game.SecretWord;
        var hintWord = isImpostor ? game.HintWord : null;

        // Generate word
        var word = await _aiPlayerService.GenerateWordAsync(
            game, currentPlayer, secretWord, hintWord, session.Settings.Language);

        // Submit word using existing game service
        var request = new SubmitWordRequest
        {
            SessionId = sessionId,
            GameId = game.GameId,
            Nickname = currentPlayerNickname,
            Word = word
        };

        var result = await _gameService.SubmitWordAsync(request);
        if (result == null)
        {
            _logger.LogWarning("AI {Nickname} word submission failed", currentPlayerNickname);
            return false;
        }

        // Broadcast the word
        await broadcastCallback(result.Value.Message);

        _logger.LogInformation("AI {Nickname} submitted word: {Word}", currentPlayerNickname, word);

        // Check if we need to continue with next AI turn
        var updatedSession = result.Value.Session;
        var updatedGame = updatedSession.CurrentGame;

        if (updatedGame?.Status == GameStatus.Playing)
        {
            // Recursively process next AI turn if needed
            await ProcessAITurnIfNeededAsync(sessionId, broadcastCallback);
        }

        return true;
    }

    public async Task<List<Vote>> ProcessAIVotesAsync(
        string sessionId,
        Func<Vote, Task> broadcastCallback)
    {
        var votes = new List<Vote>();

        var session = await _gameService.GetSessionAsync(sessionId);
        if (session?.CurrentGame == null) return votes;

        var game = session.CurrentGame;
        if (game.Status != GameStatus.Voting) return votes;

        // Get AI players who haven't voted yet
        var votedNicknames = game.Votes.Select(v => v.VoterNickname).ToHashSet();
        var aiPlayersToVote = session.Players
            .Where(p => p.IsAI && !votedNicknames.Contains(p.Nickname))
            .ToList();

        foreach (var aiPlayer in aiPlayersToVote)
        {
            _logger.LogInformation("AI {Nickname} is voting", aiPlayer.Nickname);

            // Add natural delay between votes
            await Task.Delay(_random.Next(AI_ACTION_DELAY_MIN, AI_ACTION_DELAY_MAX));

            // Generate vote
            var voteFor = await _aiPlayerService.GenerateVoteAsync(
                game, aiPlayer, game.SecretWord ?? "", session.Settings.Language);

            // Cast vote using existing game service
            var request = new VoteRequest
            {
                SessionId = sessionId,
                GameId = game.GameId,
                VoterNickname = aiPlayer.Nickname,
                VotedForNickname = voteFor
            };

            var result = await _gameService.VoteAsync(request);
            if (result == null)
            {
                _logger.LogWarning("AI {Nickname} vote failed", aiPlayer.Nickname);
                continue;
            }

            votes.Add(result.Value.Vote);

            // Broadcast the vote
            await broadcastCallback(result.Value.Vote);

            _logger.LogInformation("AI {Nickname} voted for: {VoteFor}", aiPlayer.Nickname, voteFor);

            // Refresh session for next iteration
            session = await _gameService.GetSessionAsync(sessionId);
            if (session?.CurrentGame == null) break;
            game = session.CurrentGame;
        }

        return votes;
    }

    public async Task<string?> ProcessAIGuessIfNeededAsync(string sessionId)
    {
        var session = await _gameService.GetSessionAsync(sessionId);
        if (session?.CurrentGame == null) return null;

        var game = session.CurrentGame;
        if (game.Status != GameStatus.GuessWord) return null;

        var impostorNickname = game.ImpostorNickname;
        if (impostorNickname == null) return null;

        var impostor = session.Players.FirstOrDefault(p => p.Nickname == impostorNickname);
        if (impostor == null || !impostor.IsAI) return null;

        _logger.LogInformation("AI Impostor {Nickname} is guessing the word", impostorNickname);

        // Add natural delay
        await Task.Delay(_random.Next(AI_ACTION_DELAY_MIN, AI_ACTION_DELAY_MAX));

        // Generate guess
        var guess = await _aiPlayerService.GuessSecretWordAsync(
            game,
            game.HintWord ?? "",
            impostor.Difficulty ?? AIDifficulty.Medium,
            session.Settings.Language);

        _logger.LogInformation("AI Impostor {Nickname} guessed: {Guess}", impostorNickname, guess);

        return guess;
    }
}
