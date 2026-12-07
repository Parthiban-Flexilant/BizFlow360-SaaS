using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using MediatR;

namespace BizFlow360.Application.Auth.Commands.Register;

/// <summary>
/// Handles user registration, enforcing uniqueness, normalization, and secure password hashing via ASP.NET Core Identity.
/// </summary>
public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, RegisterResult>
{
    private readonly IIdentityService _identityService;

    public RegisterCommandHandler(IIdentityService identityService)
    {
        _identityService = identityService;
    }

    public async Task<RegisterResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        // 1. Enforce unique email check
        if (await _identityService.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["Email"] = ["A user with this email address already exists."]
            });
        }

        // 2. Create the user with hashed password (no default platform-admin privileges)
        var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
            request.FirstName,
            request.LastName,
            normalizedEmail,
            request.Password,
            cancellationToken);

        if (!succeeded || userId is null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["Identity"] = errors.ToArray()
            });
        }

        var fullName = $"{request.FirstName.Trim()} {request.LastName.Trim()}";
        return new RegisterResult(userId, normalizedEmail, fullName);
    }
}
