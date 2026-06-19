namespace TodoistRoulette.Core;

public sealed class TodoistApiException : Exception
{
    public TodoistApiException(TodoistApiFailureKind kind, string message)
        : base(message)
    {
        Kind = kind;
    }

    public TodoistApiException(TodoistApiFailureKind kind, string message, Exception innerException)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public TodoistApiFailureKind Kind { get; }
}
