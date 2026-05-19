using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class InitialMessageValidator : AbstractValidator<InitialMessage>
{
    public InitialMessageValidator() => RuleFor(initialMessage => initialMessage.Content).NotEmpty().Must(content => !string.IsNullOrWhiteSpace(content)).WithMessage("Initial message content must not be blank.").MaximumLength(4_000);
}
