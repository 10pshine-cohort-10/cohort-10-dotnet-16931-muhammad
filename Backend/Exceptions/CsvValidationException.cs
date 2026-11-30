namespace TaskManagement.API.Exceptions;

public sealed class CsvValidationException : ArgumentException
{
    public CsvValidationException(int rowNumber, string field, string message)
        : base(message)
    {
        Errors = new Dictionary<string, string[]>
        {
            [$"row {rowNumber}.{field}"] = new[] { message }
        };
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}
