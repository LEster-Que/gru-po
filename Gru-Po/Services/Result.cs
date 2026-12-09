namespace gru_po.Services
{
    public enum ErrorKind
    {
        Validation,     // 400: the request breaks a rule
        Unauthorized,   // 401
        Forbidden,      // 403: logged in but not allowed
        NotFound,       // 404
        Conflict        // 409: clashes with existing data or the current state
    }

    // What a service returns: either success, or a failure with a kind and a message.
    // Controllers turn it into the right HTTP status code.
    public class Result
    {
        public bool Succeeded { get; protected init; }
        public ErrorKind Kind { get; protected init; }
        public string Error { get; protected init; } = "";

        public static Result Success() => new() { Succeeded = true };
        public static Result Invalid(string error) => new() { Kind = ErrorKind.Validation, Error = error };
        public static Result Unauthorized(string error) => new() { Kind = ErrorKind.Unauthorized, Error = error };
        public static Result Forbidden(string error) => new() { Kind = ErrorKind.Forbidden, Error = error };
        public static Result NotFound(string error) => new() { Kind = ErrorKind.NotFound, Error = error };
        public static Result Conflict(string error) => new() { Kind = ErrorKind.Conflict, Error = error };
    }

    public class Result<T> : Result
    {
        public T? Value { get; private init; }

        public static Result<T> Success(T value) => new() { Succeeded = true, Value = value };
        public new static Result<T> Invalid(string error) => new() { Kind = ErrorKind.Validation, Error = error };
        public new static Result<T> Unauthorized(string error) => new() { Kind = ErrorKind.Unauthorized, Error = error };
        public new static Result<T> Forbidden(string error) => new() { Kind = ErrorKind.Forbidden, Error = error };
        public new static Result<T> NotFound(string error) => new() { Kind = ErrorKind.NotFound, Error = error };
        public new static Result<T> Conflict(string error) => new() { Kind = ErrorKind.Conflict, Error = error };

        // Carry a failure from one result type to another
        public static Result<T> From(Result failed) => new() { Kind = failed.Kind, Error = failed.Error };
    }
}
