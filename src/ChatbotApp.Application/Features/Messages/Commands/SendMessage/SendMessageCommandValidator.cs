using FluentValidation;

namespace ChatbotApp.Application.Features.Messages.Commands.SendMessage;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.ConversationId).NotEmpty();
        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(16000);
    }
}
