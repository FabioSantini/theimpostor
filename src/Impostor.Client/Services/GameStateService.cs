using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Client.Services;

/// <summary>
/// Service for managing local game state.
/// </summary>
public class GameStateService : IGameStateService
{
    private string? _currentPlayerNickname;

    public string? Nickname { get; set; }
    public Session? CurrentSession { get; set; }
    public string? CurrentGameId { get; set; }
    public bool IsImpostor { get; set; }
    public string? SecretWord { get; set; }
    public string? HintWord { get; set; }
    public List<string> TurnOrder { get; set; } = new();
    public List<ChatMessage> ChatMessages { get; } = new();
    public GameStatus GameStatus { get; set; } = GameStatus.Waiting;
    public int CurrentRound { get; set; } = 1;
    public int TotalRounds { get; set; }
    public bool IsInfinite { get; set; }
    public string Language { get; set; } = "en";
    public WordValidationResponse? LastValidation { get; set; }
    public GameEndedResponse? GameResult { get; set; }

    public string? CurrentPlayerTurn => _currentPlayerNickname;

    public bool IsMyTurn =>
        !string.IsNullOrEmpty(Nickname) &&
        CurrentPlayerTurn == Nickname &&
        GameStatus == GameStatus.Playing;

    public bool IsCreator =>
        !string.IsNullOrEmpty(Nickname) &&
        CurrentSession?.CreatorNickname == Nickname;

    public event Action? OnStateChanged;

    public void ClearState()
    {
        CurrentSession = null;
        CurrentGameId = null;
        ClearGameState();
    }

    public void ClearGameState()
    {
        // Clear game-specific state but keep session
        IsImpostor = false;
        SecretWord = null;
        HintWord = null;
        TurnOrder.Clear();
        ChatMessages.Clear();
        GameStatus = GameStatus.Waiting;
        CurrentRound = 1;
        TotalRounds = 0;
        IsInfinite = false;
        LastValidation = null;
        GameResult = null;
        _currentPlayerNickname = null;

        NotifyStateChanged();
    }

    public void InitializeFromPayload(GameStartedPayload payload)
    {
        IsImpostor = payload.IsImpostor;
        SecretWord = payload.Word;
        HintWord = payload.HintWord;
        TurnOrder = payload.TurnOrder.ToList();
        TotalRounds = payload.TotalRounds;
        IsInfinite = payload.IsInfinite;
        Language = payload.Language;
        GameStatus = GameStatus.Playing;
        CurrentRound = 1;
        // First player in turn order starts
        _currentPlayerNickname = TurnOrder.Count > 0 ? TurnOrder[0] : null;
        ChatMessages.Clear();

        NotifyStateChanged();
    }

    public void AddChatMessage(ChatMessage message)
    {
        ChatMessages.Add(message);
        NotifyStateChanged();
    }

    public void AdvanceTurn()
    {
        // Find current index and advance
        var currentIndex = TurnOrder.IndexOf(_currentPlayerNickname ?? "");
        if (currentIndex < 0) currentIndex = 0;

        currentIndex++;

        // Check if we completed a round
        if (currentIndex >= TurnOrder.Count)
        {
            currentIndex = 0;
            CurrentRound++;
        }

        _currentPlayerNickname = TurnOrder.Count > currentIndex ? TurnOrder[currentIndex] : null;

        NotifyStateChanged();
    }

    public void SetCurrentTurn(string playerNickname, int round)
    {
        _currentPlayerNickname = playerNickname;
        CurrentRound = round;
        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke();
    }
}
