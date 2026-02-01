using FluentAssertions;
using Impostor.Shared.Models;
using Xunit;

namespace Impostor.Shared.Tests.Models;

public class ChatMessageTests
{
    [Fact]
    public void ChatMessage_ShouldHaveDefaultValues()
    {
        // Arrange & Act
        var message = new ChatMessage();

        // Assert
        message.Nickname.Should().BeEmpty();
        message.Word.Should().BeEmpty();
        message.IsValid.Should().BeFalse();
        message.Explanation.Should().BeEmpty();
        message.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void ChatMessage_ShouldSetPropertiesCorrectly()
    {
        // Arrange & Act
        var message = new ChatMessage
        {
            Nickname = "Alice",
            Word = "Pizza",
            IsValid = true,
            Explanation = "Pizza is a type of food, which matches the secret word category."
        };

        // Assert
        message.Nickname.Should().Be("Alice");
        message.Word.Should().Be("Pizza");
        message.IsValid.Should().BeTrue();
        message.Explanation.Should().Contain("food");
    }
}
