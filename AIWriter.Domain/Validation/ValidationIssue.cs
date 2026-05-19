namespace AIWriter.Domain.Validation;

public sealed class ValidationIssue
{
    public string Field { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}
