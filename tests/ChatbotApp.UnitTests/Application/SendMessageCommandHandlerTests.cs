using ChatbotApp.Application.Features.Messages.Commands.SendMessage;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Entities;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace ChatbotApp.UnitTests.Application;

public class SendMessageCommandHandlerTests
{
    [Fact]
    public async Task Handle_ConversationNotFound_Throws()
    {
        var repo = new Mock<IConversationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var current = new Mock<ICurrentUserService>();
        var claude = new Mock<IClaudeApiService>();
        current.Setup(c => c.UserId).Returns(Guid.NewGuid());

        var handler = new SendMessageCommandHandler(repo.Object, uow.Object, current.Object, claude.Object);

        var act = () => handler.Handle(new SendMessageCommand(Guid.NewGuid(), "hi"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_OtherUserConversation_Throws()
    {
        var repo = new Mock<IConversationRepository>();
        var uow = new Mock<IUnitOfWork>();
        var current = new Mock<ICurrentUserService>();
        var claude = new Mock<IClaudeApiService>();

        var conversation = Conversation.Create(Guid.NewGuid(), "T");
        current.Setup(c => c.UserId).Returns(Guid.NewGuid());
        repo.Setup(r => r.GetByIdWithMessagesAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        var handler = new SendMessageCommandHandler(repo.Object, uow.Object, current.Object, claude.Object);

        var act = () => handler.Handle(new SendMessageCommand(conversation.Id, "hi"), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenAccessException>();
    }

    [Fact]
    public async Task Handle_AppendsUserAndAssistantMessages()
    {
        var userId = Guid.NewGuid();
        var conversation = Conversation.Create(userId, "T");

        var repo = new Mock<IConversationRepository>();
        repo.Setup(r => r.GetByIdWithMessagesAsync(conversation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(conversation);

        var uow = new Mock<IUnitOfWork>();
        var current = new Mock<ICurrentUserService>();
        current.Setup(c => c.UserId).Returns(userId);

        var claude = new Mock<IClaudeApiService>();
        claude.Setup(c => c.ChatAsync(It.IsAny<IEnumerable<ChatMessage>>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(("hi there", 7, 3));

        var handler = new SendMessageCommandHandler(repo.Object, uow.Object, current.Object, claude.Object);

        var result = await handler.Handle(new SendMessageCommand(conversation.Id, "hello"), CancellationToken.None);

        result.AssistantContent.Should().Be("hi there");
        conversation.Messages.Should().HaveCount(2);
        conversation.Messages[0].Role.Should().Be(MessageRole.User);
        conversation.Messages[1].Role.Should().Be(MessageRole.Assistant);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
