using Impostor.Shared.Constants;
using Impostor.Shared.Enums;
using Impostor.Shared.Models;
using OpenAI.Chat;

namespace Impostor.Server.Services;

/// <summary>
/// AI Player service - generates words, votes, and guesses using OpenAI.
/// </summary>
public class AIPlayerService : IAIPlayerService
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<AIPlayerService> _logger;
    private static readonly Random _random = new();

    private static readonly string[] AINamePrefixes = { "Bot", "AI", "Robo", "Cyber" };

    public AIPlayerService(ChatClient chatClient, ILogger<AIPlayerService> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public async Task<string> GenerateWordAsync(Game game, Player aiPlayer, string? secretWord, string? hintWord, string language)
    {
        var difficulty = aiPlayer.Difficulty ?? AIDifficulty.Medium;
        var isImpostor = secretWord == null;
        var languageInfo = Languages.GetLanguage(language);

        // Build chat history context
        var chatHistory = string.Join(", ", game.Chat.Select(c => $"{c.Nickname}: {c.Word}"));
        if (string.IsNullOrEmpty(chatHistory)) chatHistory = "(no words yet)";

        string prompt;

        if (isImpostor)
        {
            prompt = BuildImpostorWordPrompt(hintWord, difficulty, languageInfo.EnglishName, chatHistory);
        }
        else
        {
            prompt = BuildPlayerWordPrompt(secretWord!, difficulty, languageInfo.EnglishName, chatHistory);
        }

        var word = await CallOpenAIAsync(prompt);

        _logger.LogInformation(
            "AI {Nickname} ({Difficulty}, {Role}) generated word: {Word}",
            aiPlayer.Nickname, difficulty, isImpostor ? "Impostor" : "Player", word);

        return word;
    }

    public async Task<string> GenerateVoteAsync(Game game, Player aiPlayer, string secretWord, string language)
    {
        var difficulty = aiPlayer.Difficulty ?? AIDifficulty.Medium;
        var languageInfo = Languages.GetLanguage(language);

        // Build player words summary (excluding AI's own words)
        var playerWords = game.Chat
            .GroupBy(c => c.Nickname)
            .Where(g => g.Key != aiPlayer.Nickname)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(c => c.Word))}")
            .ToList();

        var playerWordsSummary = string.Join("\n", playerWords);

        // Get list of voteable players (excluding self)
        var voteablePlayers = game.TurnOrder.Where(n => n != aiPlayer.Nickname).ToList();

        var prompt = BuildVotePrompt(secretWord, difficulty, languageInfo.EnglishName, playerWordsSummary, voteablePlayers);

        var vote = await CallOpenAIAsync(prompt);

        // Ensure vote is a valid player
        if (!voteablePlayers.Contains(vote))
        {
            vote = voteablePlayers[_random.Next(voteablePlayers.Count)];
            _logger.LogWarning("AI {Nickname} generated invalid vote, using random: {Vote}", aiPlayer.Nickname, vote);
        }

        _logger.LogInformation("AI {Nickname} ({Difficulty}) voted for: {Vote}", aiPlayer.Nickname, difficulty, vote);

        return vote;
    }

    public async Task<string> GuessSecretWordAsync(Game game, string hintWord, AIDifficulty difficulty, string language)
    {
        var languageInfo = Languages.GetLanguage(language);

        // Build chat history for context
        var chatHistory = string.Join(", ", game.Chat.Select(c => $"{c.Nickname}: {c.Word}"));

        var prompt = BuildGuessPrompt(hintWord, difficulty, languageInfo.EnglishName, chatHistory);

        var guess = await CallOpenAIAsync(prompt);

        _logger.LogInformation("AI Impostor ({Difficulty}) guessed: {Guess}", difficulty, guess);

        return guess;
    }

    public string GenerateAIName(List<Player> existingPlayers)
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

    private string BuildPlayerWordPrompt(string secretWord, AIDifficulty difficulty, string language, string chatHistory)
    {
        var difficultyInstruction = difficulty switch
        {
            AIDifficulty.Easy => "Give an OBVIOUS hint that makes the word easy to guess. Be direct.",
            AIDifficulty.Medium => "Give a BALANCED hint - not too easy, not too hard.",
            AIDifficulty.Hard => "Give a CLEVER, SUBTLE hint that connects to the word but isn't obvious.",
            _ => "Give a BALANCED hint - not too easy, not too hard."
        };

        return $"""
            You are playing a word association game as a regular player.
            The secret word is: "{secretWord}"
            Language: {language}

            Previous words in chat: {chatHistory}

            Your task: Generate ONE word that hints at the secret word.
            Difficulty instruction: {difficultyInstruction}

            RULES:
            - The word MUST be in {language}
            - Do NOT repeat words already said
            - Do NOT say the secret word itself
            - Reply with ONLY the word, nothing else

            Your word:
            """;
    }

    private string BuildImpostorWordPrompt(string? hintWord, AIDifficulty difficulty, string language, string chatHistory)
    {
        var difficultyInstruction = difficulty switch
        {
            AIDifficulty.Easy => "Make a subtle mistake that might reveal you. Don't try too hard to blend in.",
            AIDifficulty.Medium => "Try to blend in reasonably well by guessing from context.",
            AIDifficulty.Hard => "Analyze the pattern of words carefully and mimic the style perfectly. Be strategic.",
            _ => "Try to blend in reasonably well by guessing from context."
        };

        var hintContext = !string.IsNullOrEmpty(hintWord)
            ? $"Your only hint is: \"{hintWord}\" (this vaguely relates to the category)"
            : "You have no hint about the secret word.";

        return $"""
            You are the IMPOSTOR in a word association game.
            You DON'T know the secret word, but you must blend in!
            {hintContext}
            Language: {language}

            Previous words in chat: {chatHistory}

            Your task: Generate ONE word that blends in with the others.
            Difficulty instruction: {difficultyInstruction}

            RULES:
            - The word MUST be in {language}
            - Do NOT repeat words already said
            - Try to guess the theme from other players' words
            - Reply with ONLY the word, nothing else

            Your word:
            """;
    }

    private string BuildVotePrompt(string secretWord, AIDifficulty difficulty, string language, string playerWordsSummary, List<string> voteablePlayers)
    {
        var difficultyInstruction = difficulty switch
        {
            AIDifficulty.Easy => "Vote somewhat randomly. Don't analyze too much.",
            AIDifficulty.Medium => "Look for words that don't quite fit the secret word. Vote for suspicious players.",
            AIDifficulty.Hard => "Deep analysis: look for patterns, word choices that seem off, or players who might be guessing blindly.",
            _ => "Look for words that don't quite fit the secret word. Vote for suspicious players."
        };

        return $"""
            You are voting in a word association game to find the IMPOSTOR.
            The secret word was: "{secretWord}"
            Language: {language}

            Players and their words:
            {playerWordsSummary}

            You can vote for: {string.Join(", ", voteablePlayers)}

            Difficulty instruction: {difficultyInstruction}

            The impostor doesn't know the secret word, so their words might:
            - Be too generic
            - Not quite fit the theme
            - Seem like guesses rather than hints

            Reply with ONLY the nickname of who you vote for (exactly as written above):
            """;
    }

    private string BuildGuessPrompt(string hintWord, AIDifficulty difficulty, string language, string chatHistory)
    {
        var difficultyInstruction = difficulty switch
        {
            AIDifficulty.Easy => "Make a simple guess based on the hint.",
            AIDifficulty.Medium => "Analyze the chat words and hint to make an educated guess.",
            AIDifficulty.Hard => "Carefully analyze ALL words in the chat to deduce the secret word. Be strategic.",
            _ => "Analyze the chat words and hint to make an educated guess."
        };

        return $"""
            You were the IMPOSTOR and got caught! You have ONE chance to guess the secret word.
            Your hint was: "{hintWord}"
            Language: {language}

            Words that were said in the game: {chatHistory}

            Difficulty instruction: {difficultyInstruction}

            Think about what word would connect all the hints given by other players.

            RULES:
            - The word MUST be in {language}
            - Reply with ONLY your guess, nothing else

            Your guess:
            """;
    }

    private async Task<string> CallOpenAIAsync(string prompt)
    {
        try
        {
            var messages = new List<OpenAI.Chat.ChatMessage>
            {
                new SystemChatMessage("You are an AI player in a word association party game. Always respond with ONLY what is asked - a single word or nickname. No explanations."),
                new UserChatMessage(prompt)
            };

            var options = new ChatCompletionOptions
            {
                Temperature = 0.8f
            };

            var completion = await _chatClient.CompleteChatAsync(messages, options);
            var response = completion.Value.Content[0].Text.Trim();

            // Clean up response - remove quotes, punctuation, etc.
            response = response.Trim('"', '.', '!', '?', ' ', '\n', '\r');

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI OpenAI call failed");
            throw;
        }
    }
}
