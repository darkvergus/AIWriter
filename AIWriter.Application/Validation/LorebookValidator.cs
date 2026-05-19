using AIWriter.Domain.Bots;
using FluentValidation;

namespace AIWriter.Application.Validation;

public sealed class LorebookValidator : AbstractValidator<Lorebook>
{
    public LorebookValidator(IValidator<LorebookEntry> lorebookEntryValidator)
    {
        RuleFor(lorebook => lorebook.Title).MaximumLength(160);
        RuleFor(lorebook => lorebook.Title).NotEmpty().When(lorebook => lorebook.Entries.Count > 0);
        RuleFor(lorebook => lorebook.Entries).Must(DoEntriesHaveUniqueTitles).WithMessage("Lorebook entry titles must be unique.").When(lorebook => lorebook.Entries.Count > 0);
        RuleForEach(lorebook => lorebook.Entries).SetValidator(lorebookEntryValidator);
    }

    private static bool DoEntriesHaveUniqueTitles(IReadOnlyList<LorebookEntry> lorebookEntries)
    {
        HashSet<string> titleSet = new(StringComparer.OrdinalIgnoreCase);

        return lorebookEntries.All(lorebookEntry => titleSet.Add(lorebookEntry.Title.Trim()));
    }
}