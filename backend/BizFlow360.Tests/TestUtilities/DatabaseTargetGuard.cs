using System.Data;
using BizFlow360.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Tests.TestUtilities;

public sealed record DatabaseTargetIdentity(string? ServerName, string? DatabaseName);

public interface IDatabaseTargetVerifier
{
    Task<DatabaseTargetIdentity> VerifyLiveTargetAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Executes a read-only SQL Server identity check (@@SERVERNAME and DB_NAME()).
/// Must only be invoked when explicitly executing E2E seeding or cleanup.
/// </summary>
public sealed class SqlDatabaseTargetVerifier : IDatabaseTargetVerifier
{
    public async Task<DatabaseTargetIdentity> VerifyLiveTargetAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken = default)
    {
        var connection = context.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT CAST(@@SERVERNAME AS nvarchar(256)), CAST(DB_NAME() AS nvarchar(256));";
            command.CommandType = CommandType.Text;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new DatabaseTargetIdentity(null, null);
            }

            var serverName = reader.IsDBNull(0) ? null : reader.GetString(0);
            var databaseName = reader.IsDBNull(1) ? null : reader.GetString(1);

            return new DatabaseTargetIdentity(serverName, databaseName);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}

public static class DatabaseTargetGuard
{
    public const string ExpectedServerInstance = @"VASS\SQL2022";
    public const string ExpectedDatabaseName = "BizFlow360_Dev";

    public static void EnsureExactIdentity(string? serverName, string? databaseName)
    {
        var normalizedServer = serverName?.Trim();
        var normalizedDatabase = databaseName?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedServer) || string.IsNullOrWhiteSpace(normalizedDatabase))
        {
            throw new InvalidOperationException(
                "ABORT: Live database target identity could not be verified (missing @@SERVERNAME or DB_NAME()).");
        }

        if (!string.Equals(normalizedServer, ExpectedServerInstance, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"ABORT: Target SQL Server '{normalizedServer}' does not exactly match '{ExpectedServerInstance}'.");
        }

        if (!string.Equals(normalizedDatabase, ExpectedDatabaseName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"ABORT: Target database '{normalizedDatabase}' does not exactly match '{ExpectedDatabaseName}'.");
        }
    }

    public static async Task EnsureExactLiveTargetAsync(
        ApplicationDbContext context,
        IDatabaseTargetVerifier verifier,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(verifier);

        var identity = await verifier.VerifyLiveTargetAsync(context, cancellationToken);
        EnsureExactIdentity(identity.ServerName, identity.DatabaseName);
    }
}
