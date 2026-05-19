using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class ScenarioValidator : AbstractValidator<Scenario>
{
    public ScenarioValidator()
    {
        RuleFor(scenario => scenario.Title).MaximumLength(160);
        RuleFor(scenario => scenario.Description).MaximumLength(4_000);
    }
}
