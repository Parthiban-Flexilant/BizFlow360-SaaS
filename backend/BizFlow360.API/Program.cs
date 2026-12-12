using BizFlow360.API.Extensions;
using BizFlow360.API.Middleware;
using BizFlow360.Application;
using BizFlow360.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Service Registration via Extension Methods ─────────────────────────────

// Add Application Layer (MediatR, Pipeline Behaviours, FluentValidation)
builder.Services.AddApplication();

// Add Infrastructure Layer (EF Core 10, Oracle MySQL, Identity, Repositories, JWT, HealthChecks)
builder.Services.AddInfrastructure(builder.Configuration);

// Add Authentication & Authorization (JWT Bearer)
builder.Services.AddJwtAuthentication(builder.Configuration);

// Add Controllers & Response Compression
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.AddControllers();

// Add OpenAPI / Scalar UI
builder.Services.AddOpenApi();

// CORS — support frontend dev server (localhost and 127.0.0.1)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(
            "http://localhost:5173",
            "https://localhost:5173",
            "http://127.0.0.1:5173",
            "https://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// ─── Application Request Pipeline ───────────────────────────────────────────

var app = builder.Build();

// Global Exception Handling Middleware (consistent ApiResponse error format)
app.UseMiddleware<GlobalExceptionMiddleware>();

// Compress JSON API responses (Brotli/Gzip)
app.UseResponseCompression();

// CORS must precede HTTPS redirection and endpoint routing
app.UseCors("AllowFrontend");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

// Standard health check probe endpoint
app.MapHealthChecks("/health");

app.MapControllers();

app.Run();
