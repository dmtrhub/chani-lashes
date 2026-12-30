namespace ChaniLashes.Domain.Exceptions;

public abstract class DomainException : Exception
{
    protected DomainException(string message, string code) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message, string code = "resource_not_found")
        : base(message, code)
    {
    }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message, string code = "resource_conflict")
        : base(message, code)
    {
    }
}

public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message, string code = "domain_validation_error")
        : base(message, code)
    {
    }
}
