using System.Net;
using System.Text.Json;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Models;
using BizFlow360.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using ValidationException = BizFlow360.Application.Common.Exceptions.ValidationException;

namespace BizFlow360.API.Middleware;

/// <summary>
/// Global exception handling middleware.
/// Catches all unhandled exceptions and returns a consistent ApiResponse envelope.
///
/// Exception → HTTP Status mapping:
///   NotFoundException          → 404 Not Found
///   ValidationException        → 400 Bad Request
///   BusinessRuleException      → 422 Unprocessable Entity
///   ForbiddenException         → 403 Forbidden
///   UnauthorizedAccessException→ 401 Unauthorized
///   Everything else            → 500 Internal Server Error
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        int statusCode;
        object response;

        switch (exception)
        {
            case NotFoundException ex:
                statusCode = (int)HttpStatusCode.NotFound;
                response = ApiResponse.Fail(ex.Message);
                break;

            case ValidationException ex:
                statusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    Success = false,
                    Message = "One or more validation errors occurred.",
                    Errors = ex.Errors
                };
                break;

            case BusinessRuleException ex:
                statusCode = (int)HttpStatusCode.UnprocessableEntity;
                response = ApiResponse.Fail($"[{ex.RuleName}] {ex.Message}");
                break;

            case ForbiddenException ex:
                statusCode = (int)HttpStatusCode.Forbidden;
                response = ApiResponse.Fail(ex.Message);
                break;

            case ConcurrencyException ex:
                statusCode = (int)HttpStatusCode.Conflict;
                response = ApiResponse.Fail(ex.Message);
                break;

            case UnauthorizedAccessException ex:
                statusCode = (int)HttpStatusCode.Unauthorized;
                response = ApiResponse.Fail(ex.Message);
                break;

            default:
                statusCode = (int)HttpStatusCode.InternalServerError;
                response = ApiResponse.Fail(_env.IsDevelopment()
                    ? exception.ToString()
                    : "An unexpected error occurred. Please try again later.");
                break;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
