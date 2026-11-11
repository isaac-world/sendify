namespace Sendify.Domain.Common;

public sealed record DomainError(string Code);

public sealed class Result<T>
{
    private readonly T? _value;

    private Result(bool isSuccess, T? value, IReadOnlyList<DomainError> errors)
    {
        IsSuccess = isSuccess;
        _value = value;
        Errors = errors;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("result.has_no_value");

    public IReadOnlyList<DomainError> Errors { get; }

    public static Result<T> Ok(T value) => new(true, value, []);

    public static Result<T> Fail(params string[] codes)
    {
        if (codes.Length == 0)
        {
            throw new ArgumentException("result.failure_requires_error", nameof(codes));
        }

        return new Result<T>(false, default, codes.Select(code => new DomainError(code)).ToArray());
    }

    public static Result<T> Fail(IEnumerable<DomainError> errors)
    {
        var list = errors.ToArray();
        if (list.Length == 0)
        {
            throw new ArgumentException("result.failure_requires_error", nameof(errors));
        }

        return new Result<T>(false, default, list);
    }
}
