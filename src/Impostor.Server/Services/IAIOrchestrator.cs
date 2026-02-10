using Impostor.Shared.Models;

namespace Impostor.Server.Services;

/// <summary>
/// Orchestrates AI player actions without modifying core game logic.
/// Called from GameHub after human actions to trigger AI responses.
/// </summary>
public interface IAIOrchestrator
{
    /// <summary>
    /// Checks if current player is AI and processes their turn.
    /// Should be called after each turn change.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="broadcastCallback">Callback to broadcast word submission via SignalR.</param>
    /// <returns>True if AI took a turn, false if current player is human.</returns>
    Task<bool> ProcessAITurnIfNeededAsync(
        string sessionId,
        Func<ChatMessage, Task> broadcastCallback);

    /// <summary>
    /// Processes all pending AI votes.
    /// Should be called when voting phase starts.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <param name="broadcastCallback">Callback to broadcast each vote via SignalR.</param>
    /// <returns>List of AI votes cast.</returns>
    Task<List<Vote>> ProcessAIVotesAsync(
        string sessionId,
        Func<Vote, Task> broadcastCallback);

    /// <summary>
    /// Processes AI impostor's word guess when caught.
    /// </summary>
    /// <param name="sessionId">The session ID.</param>
    /// <returns>The guessed word, or null if impostor is not AI.</returns>
    Task<string?> ProcessAIGuessIfNeededAsync(string sessionId);
}
