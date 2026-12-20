using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using SolarOfThings.Core.Data;
using SolarOfThings.Core.Infrastructure;

namespace SolarOfThings.Core.Backup;

/// <summary>
/// Reconstructs a complete, verified v17 archive in a new, isolated folder.
/// No live restore, merging, activation, credentials or deletion of existing Data.
/// Document references are relocated only in the newly extracted SQLite copy.
/// The output folder must stay at its generated path; review before adoption.
/// </summary>
public sealed class OfflineRecoveryStageService
{
    public const string IncompleteMarkerName = ".recovery-incomplete";

    public static void RequireNoIncompleteRecovery(AppPaths paths)
    {
        var marker = Path.Combine(paths.DataDirectory, IncompleteMarkerName);
        if (File.Exists(marker) || Directory.Exists(marker))
            throw new InvalidDataException("Recuperación incompleta. No abrir estos datos. / Incomplete recovery. Do not open this Data directory.");
    }

    public OfflineRecoveryStageResult Stage(AppPaths activePaths, string archivePath,
        string recoveryParent, CancellationToken cancellationToken = default,
        Action<long>? bytesCopied = null)
    {
        ArgumentNullException.ThrowIfNull(activePaths);
        cancellationToken.ThrowIfCancellationRequested();
        var parent = BackupDestinationPolicy.Validate(activePaths, recoveryParent);
        if (!Directory.Exists(parent))
            throw new DirectoryNotFoundException("Select an existing isolated recovery parent.");
        var archiveFull = Path.GetFullPath(archivePath);
        if ((File.GetAttributes(archiveFull) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Linked archive is not supported.");

        // Hold a shared-read, no-write/no-delete handle for the whole operation.
        using var archiveGuard = new FileStream(archiveFull, FileMode.Open,
            FileAccess.Read, FileShare.Read);
        var sourceSha = Convert.ToHexString(SHA256.HashData(archiveGuard));
        archiveGuard.Position = 0;
        var manifest = FullBackupService.VerifyArchive(archiveFull);
        if (manifest.SchemaVersion != SqliteDatabase.CurrentSchemaVersion)
            throw new NotSupportedException("Offline relocation currently supports only schema v17.");

        var stageRoot = Path.Combine(parent, "Recovery-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(stageRoot) || File.Exists(stageRoot))
            throw new IOException("Recovery folder already exists.");
        Directory.CreateDirectory(stageRoot);
        var completed = false;
        try
        {
            var staged = new AppPaths(rootOverride: stageRoot);
            var marker = Path.Combine(staged.DataDirectory, IncompleteMarkerName);
            using (var pending = new FileStream(marker, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                pending.Write(System.Text.Encoding.UTF8.GetBytes("RECOVERY_NOT_READY"));
                pending.Flush(flushToDisk: true);
            }
            using var stageLease = DataDirectoryLease.Acquire(staged);
            long allCopied = 0;
            var files = manifest.Files.ToDictionary(x => x.RelativePath, StringComparer.OrdinalIgnoreCase);
            using (var zip = new ZipArchive(archiveGuard, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var item in manifest.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var entry = zip.GetEntry(item.RelativePath)
                        ?? throw new InvalidDataException("Missing verified entry.");
                    var destination = Destination(staged, item.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    using var input = entry.Open();
                    using var output = new FileStream(destination, FileMode.CreateNew,
                        FileAccess.Write, FileShare.None);
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    var buffer = new byte[1024 * 1024];
                    long total = 0;
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) != 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        checked { total += read; }
                        if (total > item.Size)
                            throw new InvalidDataException("Archive changed during recovery.");
                        hash.AppendData(buffer, 0, read);
                        output.Write(buffer, 0, read);
                        checked { allCopied += read; }
                        bytesCopied?.Invoke(allCopied);
                        cancellationToken.ThrowIfCancellationRequested();
                    }
                    if (total != item.Size || !string.Equals(
                        Convert.ToHexString(hash.GetHashAndReset()), item.Sha256,
                        StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Recovered file checksum differs.");
                    output.Flush(flushToDisk: true);
                }
            }

            var relocated = RelocateDocuments(staged, files, cancellationToken);
            archiveGuard.Position = 0;
            if (Convert.ToHexString(SHA256.HashData(archiveGuard)) != sourceSha)
                throw new InvalidDataException("Source archive changed during recovery.");
            cancellationToken.ThrowIfCancellationRequested();
            var dbSha = Hash(staged.DatabasePath);
            var receipt = new OfflineRecoveryStageResult(stageRoot, staged.DataDirectory,
                sourceSha, dbSha, manifest.SchemaVersion, manifest.Files.Count, relocated,
                "STAGED_FOR_REVIEW_NOT_ACTIVATED");
            // Receipt is written only after the entire validation succeeds.
            File.WriteAllText(Path.Combine(stageRoot, "recovery-receipt.json"),
                System.Text.Json.JsonSerializer.Serialize(receipt,
                    new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            File.Delete(marker);
            completed = true;
            return receipt;
        }
        finally
        {
            if (!completed && Directory.Exists(stageRoot))
            {
                // Only this invocation's new staging folder. Never touch the source,
                // active Data, prior backups or previously completed recovery folders.
                try { Directory.Delete(stageRoot, recursive: true); }
                catch (IOException) { /* Incomplete stage has no success receipt. */ }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    private static string Destination(AppPaths staged, string name)
    {
        if (name == "database/energy.db")
            return staged.DatabasePath;
        const string prefix = "documents/";
        if (!name.StartsWith("documents/Bills/", StringComparison.Ordinal) &&
            !name.StartsWith("documents/Tariffs/", StringComparison.Ordinal))
            throw new InvalidDataException("Unsupported recovery file.");
        var full = Path.GetFullPath(Path.Combine(staged.DataDirectory,
            name[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));
        var root = Path.TrimEndingDirectorySeparator(staged.DataDirectory) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Unsafe recovery path.");
        return full;
    }

    private static int RelocateDocuments(AppPaths staged,
        IReadOnlyDictionary<string, CompleteBackupEntry> files, CancellationToken cancellationToken)
    {
        var count = 0;
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = staged.DatabasePath, Mode = SqliteOpenMode.ReadWrite, Pooling = false
        }.ToString());
        connection.Open();
        using (var pragma = connection.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=DELETE;";
            pragma.ExecuteNonQuery();
        }
        using var transaction = connection.BeginTransaction();
        foreach (var (table, category) in new[]
        {
            ("utility_bill_document", "Bills"), ("tariff_publication", "Tariffs")
        })
        {
            var originals = new List<string>();
            using (var query = connection.CreateCommand())
            {
                query.Transaction = transaction;
                query.CommandText = $"SELECT DISTINCT local_pdf_path FROM {table} WHERE local_pdf_path IS NOT NULL AND TRIM(local_pdf_path) <> '';";
                using var rows = query.ExecuteReader();
                while (rows.Read()) originals.Add(rows.GetString(0));
            }
            foreach (var old in originals)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var normalized = old.Replace('\\', '/');
                var anchor = "/" + category + "/";
                var matches = new List<CompleteBackupEntry>();
                for (var offset = 0; ;)
                {
                    var at = normalized.IndexOf(anchor, offset, StringComparison.OrdinalIgnoreCase);
                    if (at < 0) break;
                    if (files.TryGetValue("documents/" + category + "/" +
                        normalized[(at + anchor.Length)..], out var matched))
                        matches.Add(matched);
                    offset = at + anchor.Length;
                }
                if (matches.Count != 1)
                    throw new InvalidDataException("Original document has no unique recovery path.");
                var replacement = Destination(staged, matches[0].RelativePath);
                if (!File.Exists(replacement))
                    throw new InvalidDataException("Recovered document missing.");
                using var update = connection.CreateCommand();
                update.Transaction = transaction;
                update.CommandText = $"UPDATE {table} SET local_pdf_path=$new WHERE local_pdf_path=$old;";
                update.Parameters.AddWithValue("$new", replacement);
                update.Parameters.AddWithValue("$old", old);
                count += update.ExecuteNonQuery();
            }
        }
        cancellationToken.ThrowIfCancellationRequested();
        transaction.Commit();
        IsolatedRecoveryTargetHealth.RequireHealthy(connection);
        return count;
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}

public sealed record OfflineRecoveryStageResult(string StageRoot, string DataDirectory,
    string SourceArchiveSha256, string StagedDatabaseSha256, int SchemaVersion,
    int FilesRecovered, int DocumentReferencesRelocated, string Status);
