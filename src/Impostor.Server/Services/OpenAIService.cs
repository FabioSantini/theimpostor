using System.ClientModel;
using System.Text.Json;
using Impostor.Shared.Constants;
using Impostor.Shared.DTOs.Responses;
using OpenAI.Chat;

namespace Impostor.Server.Services;

/// <summary>
/// OpenAI implementation for word generation and validation.
/// </summary>
public class OpenAIService : IOpenAIService
{
    private readonly ChatClient _chatClient;
    private readonly ILogger<OpenAIService> _logger;

    public OpenAIService(ChatClient chatClient, ILogger<OpenAIService> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    private static readonly Random _random = new();

    public async Task<string> GenerateWordAsync(List<string> categories, string language)
    {
        var languageInfo = Languages.GetLanguage(language);
        var categoriesText = string.Join(", ", categories);

        // Add strong randomness
        var randomSeed = _random.Next(1, 100000);
        var timestamp = DateTime.UtcNow.Ticks;
        var randomCategory = categories[_random.Next(categories.Count)];
        var randomLetter = (char)('A' + _random.Next(26));

        var prompt = $"""
            You are a word generator for a party game.
            Session ID: {randomSeed}-{timestamp}

            Generate ONE random word from the category: {randomCategory}

            CRITICAL RULES:
            1. The word MUST be in {languageInfo.EnglishName} language. Do NOT use English words if the language is different.
            2. Pick a random word - it can be common or uncommon, simple or complex, just make it random.
            3. Try to start with the letter "{randomLetter}" if possible, but it's not mandatory.
            4. Imagine picking randomly from position {_random.Next(1, 200)} in a list of words for this category.
            5. The word should be recognizable by most people.

            Reply with ONLY the word in {languageInfo.EnglishName}. No punctuation, no explanation, no translation.
            """;

        var response = await CallOpenAIAsync(prompt, temperature: 1.2f);
        var word = response.Trim().Trim('"', '.', '!');

        _logger.LogInformation("Generated word: {Word} (language: {Language}, category: {Category})",
            word, language, randomCategory);

        return word;
    }

    public async Task<string> GenerateHintWordAsync(string secretWord, string language)
    {
        var languageInfo = Languages.GetLanguage(language);

        var prompt = $"""
            You are helping create a hint for a party game.

            The secret word is: "{secretWord}"

            CRITICAL: The hint MUST be written in {languageInfo.EnglishName} language only. Do NOT use English if the language is different.

            Generate a short hint (1-3 words) that is related to the secret word but not too obvious.
            The hint should help someone guess the general category without giving away the exact word.

            Examples (in Italian):
            - "Cane" → "Quattro zampe" or "Animale fedele"
            - "Pizza" → "Piatto italiano" or "Cibo rotondo"
            - "Parigi" → "Torre Eiffel" or "Capitale francese"

            Reply with ONLY the hint in {languageInfo.EnglishName}. No English words, no punctuation, no explanation.
            """;

        var response = await CallOpenAIAsync(prompt);
        var hint = response.Trim().Trim('"', '.', '!');

        _logger.LogInformation("Generated hint for '{SecretWord}': {Hint}", secretWord, hint);

        return hint;
    }

    public async Task<WordValidationResponse> ValidateWordAsync(
        string secretWord,
        string playerWord,
        string language)
    {
        var languageInfo = Languages.GetLanguage(language);

        var jsonFormat = """{"valid": true/false, "explanation": "Brief explanation (max 30 words)"}""";

        var prompt = $"""
            Act as an impartial and knowledgeable judge for a word association game.

            Secret Word: "{secretWord}"
            Player Word: "{playerWord}"
            Language: {languageInfo.EnglishName}

            Your task is to determine if there is a logical, cultural, thematic, or contextual connection between the two words.

            VALIDATION RULES:

            ACCEPT:
            - Direct connections (e.g., "Pizza" -> "Mozzarella")
            - Indirect but famous connections (e.g., "Opera House" -> "Mission Impossible" because of the famous movie scene)
            - Cultural references (e.g., "Godfather" -> "Al Pacino" or "Mafia")
            - Thematic associations (e.g., "Christmas" -> "Snow" or "Santa")
            - Category members (e.g., "Dog" -> "Animal")

            REJECT:
            - Words too generic that could connect to anything (e.g., "Thing", "Object", "Nice", "Good")
            - Clearly nonsensical connections (e.g., "Opera House" -> "Tire")
            - The exact same word as the secret word
            - Random gibberish or unrelated words

            Reply ONLY in this exact JSON format (no markdown, no code blocks):
            {jsonFormat}
            The explanation must be in {languageInfo.EnglishName}.
            """;

        var response = await CallOpenAIAsync(prompt);

        try
        {
            // Clean up response - remove markdown code blocks if present
            var jsonText = response
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            var result = JsonSerializer.Deserialize<ValidationResult>(jsonText, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result != null)
            {
                _logger.LogInformation(
                    "Validated word '{PlayerWord}' against '{SecretWord}': {Valid} - {Explanation}",
                    playerWord, secretWord, result.Valid, result.Explanation);

                return result.Valid
                    ? WordValidationResponse.Valid(result.Explanation ?? "Valid connection")
                    : WordValidationResponse.Invalid(result.Explanation ?? "No valid connection found");
            }
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Failed to parse OpenAI response: {Response}", response);
        }

        // Fallback - if we can't parse, be lenient and accept
        _logger.LogWarning("Falling back to accepting word '{PlayerWord}' due to parse error", playerWord);
        return WordValidationResponse.Valid("Connection accepted");
    }

    private async Task<string> CallOpenAIAsync(string prompt, float? temperature = null)
    {
        try
        {
            var messages = new List<ChatMessage>
            {
                new SystemChatMessage("You are a helpful assistant for a word-based party game. Always respond concisely and follow the exact format requested."),
                new UserChatMessage(prompt)
            };

            var options = new ChatCompletionOptions();
            if (temperature.HasValue)
            {
                options.Temperature = temperature.Value;
            }

            var completion = await _chatClient.CompleteChatAsync(messages, options);

            return completion.Value.Content[0].Text;
        }
        catch (ClientResultException ex)
        {
            _logger.LogError(ex, "OpenAI API error");
            throw new InvalidOperationException("Failed to communicate with OpenAI", ex);
        }
    }

    private class ValidationResult
    {
        public bool Valid { get; set; }
        public string? Explanation { get; set; }
    }
}
