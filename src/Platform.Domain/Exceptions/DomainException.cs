namespace Platform.Domain.Exceptions;

public sealed class DomainException : Exception
{
    public string Code { get; }
    public int HttpStatus { get; }
    public IReadOnlyDictionary<string, string[]>? Fields { get; }

    public DomainException(
        string code,
        string message,
        int httpStatus = 400,
        IReadOnlyDictionary<string, string[]>? fields = null)
        : base(message)
    {
        Code = code;
        HttpStatus = httpStatus;
        Fields = fields;
    }
}
