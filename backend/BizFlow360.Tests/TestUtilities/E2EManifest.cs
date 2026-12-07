using System.Text.Json;
using System.Text.Json.Serialization;

namespace BizFlow360.Tests.TestUtilities;

public enum E2EManifestStatus
{
    Pending = 0,
    Committed = 1,
    RecoveryRequired = 2,
    CleanedUp = 3
}

public sealed record E2ETargetIdentity(
    string ServerInstance,
    string DatabaseName);

public sealed record E2EManifestEntityIds(
    IReadOnlyList<string> UserIds,
    IReadOnlyList<Guid> OrganizationIds,
    IReadOnlyList<Guid> BranchIds,
    IReadOnlyList<Guid> MemberIds,
    IReadOnlyList<Guid> RefreshTokenIds);

public sealed record E2EManifest(
    string Version,
    E2EManifestStatus Status,
    E2ETargetIdentity Target,
    DateTime CreatedAtUtc,
    DateTime? CommittedAtUtc,
    E2EManifestEntityIds EntityIds);

public static class E2EManifestStore
{
    public const string PendingFileName = "e2e-manifest.pending.json";
    public const string CommittedFileName = "e2e-manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string GetPendingPath(string directory) =>
        Path.Combine(directory, PendingFileName);

    public static string GetCommittedPath(string directory) =>
        Path.Combine(directory, CommittedFileName);

    public static async Task WritePendingAsync(
        string pendingPath,
        E2EManifest manifest,
        CancellationToken cancellationToken = default)
    {
        var dir = Path.GetDirectoryName(pendingPath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var pendingManifest = manifest with { Status = E2EManifestStatus.Pending, CommittedAtUtc = null };
        var json = JsonSerializer.Serialize(pendingManifest, JsonOptions);
        await File.WriteAllTextAsync(pendingPath, json, cancellationToken);
    }

    public static async Task CommitManifestAsync(
        string pendingPath,
        string committedPath,
        E2EManifest manifest,
        CancellationToken cancellationToken = default)
    {
        var committed = manifest with
        {
            Status = E2EManifestStatus.Committed,
            CommittedAtUtc = DateTime.UtcNow
        };

        var json = JsonSerializer.Serialize(committed, JsonOptions);
        var tempPath = committedPath + ".tmp";
        await File.WriteAllTextAsync(tempPath, json, cancellationToken);
        File.Move(tempPath, committedPath, overwrite: true);

        if (File.Exists(pendingPath))
        {
            File.Delete(pendingPath);
        }
    }

    public static async Task<E2EManifest?> ReadAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        return JsonSerializer.Deserialize<E2EManifest>(json, JsonOptions);
    }
}
