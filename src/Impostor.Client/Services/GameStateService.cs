using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Client.Services;

/// <summary>
/// Service for managing local game state.
/// </summary>
public class GameStateService : IGameStateService
{
    private int _currentTurnIndex;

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

    public string? CurrentPlayerTurn =>
        TurnOrder.Count > 0 && _currentTurnIndex < TurnOrder.Count
            ? TurnOrder[_currentTurnIndex]
            : null;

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
        _currentTurnIndex = 0;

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
        _currentTurnIndex = 0;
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
        _currentTurnIndex++;

        // Check if we completed a round
        if (_currentTurnIndex >= TurnOrder.Count)
        {
            _currentTurnIndex = 0;
            CurrentRound++;
        }

        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        OnStateChanged?.Invoke();
    }
}
