using Impostor.Shared.DTOs.Responses;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;

namespace Impostor.Client.Services;

/// <summary>
/// Service for managing local game state.
/// </summary>
public interface IGameStateService
{
    /// <summary>
    /// Current player's nickname.
    /// </summary>
    string? Nickname { get; set; }

    /// <summary>
    /// Current session.
    /// </summary>
    Session? CurrentSession { get; set; }

    /// <summary>
    /// Current game ID.
    /// </summary>
    string? CurrentGameId { get; set; }

    /// <summary>
    /// Whether current player is the impostor.
    /// </summary>
    bool IsImpostor { get; set; }

    /// <summary>
    /// Secret word (null for impostor).
    /// </summary>
    string? SecretWord { get; set; }

    /// <summary>
    /// Hint word (for impostor only).
    /// </summary>
    string? HintWord { get; set; }

    /// <summary>
    /// Turn order for the current game.
    /// </summary>
    List<string> TurnOrder { get; set; }

    /// <summary>
    /// Chat messages in the current game.
    /// </summary>
    List<ChatMessage> ChatMessages { get; }

    /// <summary>
    /// Current game status.
    /// </summary>
    GameStatus GameStatus { get; set; }

    /// <summary>
    /// Current round number.
    /// </summary>
    int CurrentRound { get; set; }

    /// <summary>
    /// Total number of rounds.
    /// </summary>
    int TotalRounds { get; set; }

    /// <summary>
    /// Whether the game is infinite mode.
    /// </summary>
    bool IsInfinite { get; set; }

    /// <summary>
    /// Language for word generation.
    /// </summary>
    string Language { get; set; }

    /// <summary>
    /// Last word validation result (persists across component recreations).
    /// </summary>
    WordValidationResponse? LastValidation { get; set; }

    /// <summary>
    /// Game result from server (set when game ends).
    /// </summary>
    GameEndedResponse? GameResult { get; set; }

    /// <summary>
    /// Whose turn it is currently.
    /// </summary>
    string? CurrentPlayerTurn { get; }

    /// <summary>
    /// Whether it's the current player's turn.
    /// </summary>
    bool IsMyTurn { get; }

    /// <summary>
    /// Whether current player is the creator.
    /// </summary>
    bool IsCreator { get; }

    /// <summary>
    /// Clear all game state.
    /// </summary>
    void ClearState();

    /// <summary>
    /// Clears only game-specific state, keeping session data.
    /// </summary>
    void ClearGameState();

    /// <summary>
    /// Initialize game state from server payload.
    /// </summary>
    void InitializeFromPayload(GameStartedPayload payload);

    /// <summary>
    /// Add a chat message.
    /// </summary>
    void AddChatMessage(ChatMessage message);

    /// <summary>
    /// Advance to the next turn.
    /// </summary>
    void AdvanceTurn();

    /// <summary>
    /// Set the current turn from server (source of truth).
    /// </summary>
    void SetCurrentTurn(string playerNickname, int round);

    /// <summary>
    /// Event fired when state changes.
    /// </summary>
    event Action? OnStateChanged;
}
