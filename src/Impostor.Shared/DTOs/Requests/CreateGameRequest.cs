using Impostor.Shared.Models;

namespace Impostor.Shared.DTOs.Requests;

/// <summary>
/// Request to create a new game session.
/// </summary>
public class CreateGameRequest
{
    /// <summary>
    /// Nickname of the player creating the game.
    /// </summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>
    /// Game configuration settings.
    /// </summary>
    public GameSettings Settings { get; set; } = new();
}
