namespace Pulse.Shared.Kernel;

/// <summary>
/// Base class for all persisted domain entities across every module.
/// </summary>
public abstract class Entity
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// A lightweight, boxed result type used at module boundaries so that
/// one module never needs to catch another module's exceptions to
/// know whether an operation succeeded.
/// </summary>
public class Result
{
    public bool Succeeded { get; }
    public string? Error { get; }

    protected Result(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(string error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(string error) => new(default, false, error);
}

public class Result<T> : Result
{
    public T? Value { get; }

    internal Result(T? value, bool succeeded, string? error) : base(succeeded, error)
    {
        Value = value;
    }
}
