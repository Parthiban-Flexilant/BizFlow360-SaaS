namespace BizFlow360.Domain.Common;

/// <summary>
/// Base class for domain-level business rule violations.
/// Throw this (or a subclass) from entities when an invariant is broken.
/// The global exception handler maps it to HTTP 422 Unprocessable Entity.
/// </summary>
public class BusinessRuleException : Exception
{
    public string RuleName { get; }

    public BusinessRuleException(string ruleName, string message)
        : base(message)
    {
        RuleName = ruleName;
    }
}
