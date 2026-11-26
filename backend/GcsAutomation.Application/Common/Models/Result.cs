namespace GcsAutomation.Application.Common.Models;

public sealed class Result<T>
{
    public bool Succeeded { get; }
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool succeeded, T? value, string? error)
    {
        Succeeded = succeeded;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(string error) => new(false, default, error);
}

public sealed record WorkflowNotificationDto(
    Guid UpdateJobId,
    string JobReferenceNumber,
    string EventType,
    string Status,
    string Message,
    bool RequiresEmployeeAction,
    DateTimeOffset OccurredAtUtc);
