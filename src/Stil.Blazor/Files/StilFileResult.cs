namespace Stil.Blazor;

/// <summary>Why a file source did not do what was asked.</summary>
public enum StilFileProblem
{
    /// <summary>The file or folder is not there, or a path that should be a folder is a file.</summary>
    NotFound,

    /// <summary>Something with that name is already in the folder.</summary>
    AlreadyExists,

    /// <summary>The source does not allow it, for example a change to a read-only source or to the top folder.</summary>
    NotAllowed,

    /// <summary>The name or path is not allowed: see <see cref="StilFilePath.IsValidName"/>.</summary>
    InvalidName,

    /// <summary>The file is larger than the source accepts.</summary>
    TooLarge,

    /// <summary>Something else went wrong; the message says what.</summary>
    Failed,
}

/// <summary>
/// What a file source did: done, or a <see cref="StilFileProblem"/> and a message. A source reports a
/// refusal or a missing file this way rather than with an exception, so the file manager can show it.
/// </summary>
public class StilFileResult
{
    private protected StilFileResult(StilFileProblem? problem, string? message)
    {
        Problem = problem;
        Message = message;
    }

    /// <summary>Why it was not done, or null when it was.</summary>
    public StilFileProblem? Problem { get; }

    /// <summary>A message about the problem for the user or a log, or null.</summary>
    public string? Message { get; }

    /// <summary>True when it was done.</summary>
    public bool Succeeded => Problem is null;

    /// <summary>Done.</summary>
    public static StilFileResult Ok() => new(null, null);

    /// <summary>Done, with a value.</summary>
    public static StilFileResult<T> Ok<T>(T value) => new(value, null, null);

    /// <summary>Not done, for this reason.</summary>
    public static StilFileResult Fail(StilFileProblem problem, string? message = null) => new(problem, message);

    /// <summary>Not done, for this reason, where a value was expected.</summary>
    public static StilFileResult<T> Fail<T>(StilFileProblem problem, string? message = null) => new(default, problem, message);
}

/// <summary>What a file source did, with the value it returns when it was done.</summary>
public sealed class StilFileResult<T> : StilFileResult
{
    internal StilFileResult(T? value, StilFileProblem? problem, string? message)
        : base(problem, message) => Value = value;

    /// <summary>The value when it was done; default when it was not.</summary>
    public T? Value { get; }
}
