namespace Impostor.Shared.Enums;

/// <summary>
/// Difficulty levels for AI players.
/// </summary>
public enum AIDifficulty
{
    /// <summary>
    /// Easy AI - obvious hints, poor bluffing, random voting.
    /// </summary>
    Easy,

    /// <summary>
    /// Medium AI - balanced hints, decent bluffing, analyzes words.
    /// </summary>
    Medium,

    /// <summary>
    /// Hard AI - clever hints, sophisticated bluffing, deep analysis.
    /// </summary>
    Hard
}
