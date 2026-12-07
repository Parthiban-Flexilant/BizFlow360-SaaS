using System.Net.Mail;
using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.ValueObjects;

/// <summary>
/// Value Object representing a validated email address.
/// Equality is based on the normalised (lowercase) value.
/// </summary>
public sealed class Email : ValueObject
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Email Create(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        var normalised = email.Trim().ToLowerInvariant();

        if (!MailAddress.TryCreate(normalised, out var parsed) ||
            parsed.Address != normalised ||
            !normalised.Contains('.') ||
            normalised.StartsWith('@') ||
            normalised.EndsWith('@'))
        {
            throw new BusinessRuleException("InvalidEmail", $"'{email}' is not a valid email address.");
        }

        return new Email(normalised);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
