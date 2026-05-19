using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class LorebookEntryValidator : AbstractValidator<LorebookEntry>
{
    public LorebookEntryValidator()
    {
        RuleFor(lorebookEntry => lorebookEntry.Title).NotEmpty().MaximumLength(160);

        RuleFor(lorebookEntry => lorebookEntry.Keywords).NotEmpty().Must(keywords => keywords.All(keyword => !string.IsNullOrWhiteSpace(keyword)))
            .WithMessage("Keywords must not contain blank values.").Must(DoKeywordsHaveNoDuplicates).WithMessage("Keywords must be unique within an entry.");
        RuleForEach(lorebookEntry => lorebookEntry.Keywords).MaximumLength(80);
        RuleFor(lorebookEntry => lorebookEntry.Description).NotEmpty().MaximumLength(4_000);
    }

    private static bool DoKeywordsHaveNoDuplicates(IReadOnlyList<string> keywords)
    {
        HashSet<string> keywordSet = new(StringComparer.Ordinal);

        return keywords.All(keyword => keywordSet.Add(NormalizeKeyword(keyword)));
    }

    private static string NormalizeKeyword(string keyword)
    {
        string[] keywordWords = keyword.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string normalizedKeyword = string.Join(" ", keywordWords);

        return normalizedKeyword;
    }
}
