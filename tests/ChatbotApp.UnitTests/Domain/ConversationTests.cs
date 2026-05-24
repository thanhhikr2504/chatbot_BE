using ChatbotApp.Domain.Entities;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Events;
using FluentAssertions;
using Xunit;

namespace ChatbotApp.UnitTests.Domain;

public class ConversationTests
{
    [Fact]
    public void Create_SetsDefaults_AndRaisesEvent()
    {
        var userId = Guid.NewGuid();

        var conversation = Conversation.Create(userId, "Test");

        conversation.UserId.Should().Be(userId);
        conversation.Title.Should().Be("Test");
        conversation.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<ConversationCreatedEvent>();
    }

    [Fact]
    public void Create_WithEmptyTitle_UsesDefault()
    {
        var conversation = Conversation.Create(Guid.NewGuid(), "");
        conversation.Title.Should().Be("New Conversation");
    }

    [Fact]
    public void AddMessage_AppendsMessage_AndRaisesEvent()
    {
        var conversation = Conversation.Create(Guid.NewGuid(), "Test");
        conversation.ClearDomainEvents();

        var message = conversation.AddMessage(MessageRole.User, "hello", 5);

        message.Should().NotBeNull();
        conversation.Messages.Should().ContainSingle().Which.Should().Be(message);
        conversation.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<MessageAddedEvent>();
    }
}
