namespace BizFlow360.Tests.TestUtilities;

public sealed record E2ERecoveryReport(
    bool Exists,
    string? FilePath,
    E2EManifestStatus? Status,
    E2ETargetIdentity? Target,
    E2EManifestEntityIds? EntityIds,
    bool IsIncomplete,
    bool RequiresManualVerification,
    string Summary);

/// <summary>
/// Read-only inspection utility for pending or committed E2E manifests.
/// Never performs automatic database cleanup or file deletion.
/// </summary>
public static class E2EManifestRecoveryInspector
{
    public static async Task<E2ERecoveryReport> InspectAsync(
        string manifestDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(manifestDirectory);

        var pendingPath = E2EManifestStore.GetPendingPath(manifestDirectory);
        var committedPath = E2EManifestStore.GetCommittedPath(manifestDirectory);

        if (File.Exists(pendingPath))
        {
            var pending = await E2EManifestStore.ReadAsync(pendingPath, cancellationToken);
            return new E2ERecoveryReport(
                Exists: true,
                FilePath: pendingPath,
                Status: pending?.Status ?? E2EManifestStatus.RecoveryRequired,
                Target: pending?.Target,
                EntityIds: pending?.EntityIds,
                IsIncomplete: true,
                RequiresManualVerification: true,
                Summary: "Pending E2E manifest detected. Transaction may have committed or rolled back before finalization; manual verification of exact recorded IDs is required before any cleanup.");
        }

        if (File.Exists(committedPath))
        {
            var committed = await E2EManifestStore.ReadAsync(committedPath, cancellationToken);
            return new E2ERecoveryReport(
                Exists: true,
                FilePath: committedPath,
                Status: committed?.Status,
                Target: committed?.Target,
                EntityIds: committed?.EntityIds,
                IsIncomplete: committed?.Status != E2EManifestStatus.Committed,
                RequiresManualVerification: committed?.Status != E2EManifestStatus.Committed,
                Summary: committed?.Status == E2EManifestStatus.Committed
                    ? "Committed E2E manifest found with exact entity IDs."
                    : "Manifest exists in non-committed state; manual verification required.");
        }

        return new E2ERecoveryReport(
            Exists: false,
            FilePath: null,
            Status: null,
            Target: null,
            EntityIds: null,
            IsIncomplete: false,
            RequiresManualVerification: false,
            Summary: "No pending or committed E2E manifest found.");
    }
}
