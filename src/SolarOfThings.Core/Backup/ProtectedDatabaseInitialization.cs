using SolarOfThings.Core.Data;

namespace SolarOfThings.Core.Backup;

/// <summary>
/// Shared startup gate: recheck the inspected schema and require a verified
/// complete backup before initializing an older database. The caller holds
/// the Data lease and obtains explicit migration consent. No automatic restore.
/// </summary>
public static class ProtectedDatabaseInitialization
{
    public static CompleteBackupResult? Run(SqliteDatabase database,
        FullBackupService backups, int? inspectedSchema, bool migrationApproved,
        string version, string build, string revision)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(backups);
        int? current = File.Exists(database.DatabasePath)
            ? database.ReadExistingSchemaVersion() : null;
        if (current != inspectedSchema)
            throw new InvalidOperationException("Database state changed since inspection.");
        CompleteBackupResult? receipt = null;
        if (current.HasValue && current.Value < SqliteDatabase.CurrentSchemaVersion)
        {
            if (!migrationApproved)
                throw new InvalidOperationException("Migration was not approved.");
            try
            {
                receipt = backups.Create(version, build, revision);
                if (receipt.IntegrityStatus != "PASS" || receipt.SchemaVersion != current.Value)
                    throw new InvalidDataException("Pre-migration backup is not verified for the inspected schema.");
                // Recheck the published archive, not just the producer's receipt.
                var verified = backups.VerifyLocal(receipt.Path);
                if (verified.SchemaVersion != current.Value ||
                    !string.Equals(receipt.Sha256, verified.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Published backup differs from the verified receipt.");
            }
            catch (Exception ex)
            {
                throw new MigrationBackupException("Verified complete backup failed. Migration did not begin.", ex);
            }
        }
        if (current.HasValue && database.ReadExistingSchemaVersion() != current.Value)
            throw new InvalidOperationException("Database schema changed before initialization.");
        if (!current.HasValue && File.Exists(database.DatabasePath))
            throw new InvalidOperationException("A database appeared after inspection.");
        database.Initialize();
        return receipt;
    }
}

public sealed class MigrationBackupException(string message, Exception inner)
    : IOException(message, inner);
