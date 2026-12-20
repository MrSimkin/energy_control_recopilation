using Microsoft.Data.Sqlite;
using SolarOfThings.Core.Backup;
using SolarOfThings.Core.Data;
using SolarOfThings.Core.Infrastructure;

internal static class OfflineRecoverySmoke
{
    public static void Run(AppPaths source, CompleteBackupResult backup, string root)
    {
        var parent = Path.Combine(root, "offline-recovery");
        Directory.CreateDirectory(parent);
        var service = new OfflineRecoveryStageService();
        var result = service.Stage(source, backup.Path, parent);
        if (result.Status != "STAGED_FOR_REVIEW_NOT_ACTIVATED" ||
            result.SchemaVersion != 17 || result.DocumentReferencesRelocated < 1 ||
            !string.Equals(result.SourceArchiveSha256, backup.Sha256, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(Path.Combine(result.StageRoot, "recovery-receipt.json")))
            throw new InvalidOperationException("Offline recovery receipt failed.");
        var paths = new AppPaths(rootOverride: result.StageRoot);
        var db = new SqliteDatabase(paths);
        using (var c = SqliteDatabase.FromReadOnlySnapshot(paths.DatabasePath).OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = "SELECT local_pdf_path FROM utility_bill_document WHERE original_file_name='smoke-original-bill.txt';";
            var path = Convert.ToString(q.ExecuteScalar());
            if (path != Path.Combine(paths.UtilityBillDirectory, "smoke-original-bill.txt") ||
                !File.Exists(path))
                throw new InvalidOperationException("Document was not relocated to isolated copy.");
            q.CommandText = "SELECT COUNT(*) FROM history_sample WHERE device_id='recovery-sim';";
            if (Convert.ToInt32(q.ExecuteScalar()) != 4)
                throw new InvalidOperationException("Recovered history differs from archive.");
            q.CommandText = "SELECT value FROM app_setting WHERE key='smoke.preview.source-only';";
            if (Convert.ToString(q.ExecuteScalar()) != "only-in-backup")
                throw new InvalidOperationException("Recovered settings differ from archive.");
        }
        // Repackage the relocated database and docs through the real verification
        // path, proving absolute references now resolve within the new Data.
        var replay = new FullBackupService(db, paths).Create("1.0.0-dev.1", "synthetic", "recovery");
        if (FullBackupService.VerifyArchive(replay.Path).Files.Count != backup.FileCount)
            throw new InvalidOperationException("Recovered archive has lost files.");
        using (var original = SqliteDatabase.FromReadOnlySnapshot(source.DatabasePath).OpenConnection())
        using (var q = original.CreateCommand())
        {
            q.CommandText = "SELECT local_pdf_path FROM utility_bill_document WHERE original_file_name='smoke-original-bill.txt';";
            if (Convert.ToString(q.ExecuteScalar()) != Path.Combine(source.UtilityBillDirectory, "smoke-original-bill.txt"))
                throw new InvalidOperationException("Original document reference changed.");
        }
        var before = Directory.GetDirectories(parent).Length;
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        try
        {
            service.Stage(source, backup.Path, parent, canceled.Token);
            throw new InvalidOperationException("Cancelled recovery was accepted.");
        }
        catch (OperationCanceledException) { }
        using var interrupted = new CancellationTokenSource();
        var reachedCopy = false;
        try
        {
            service.Stage(source, backup.Path, parent, interrupted.Token, bytes =>
            {
                if (bytes <= 0) throw new InvalidOperationException("No copied bytes.");
                reachedCopy = true;
                interrupted.Cancel();
            });
            throw new InvalidOperationException("Interrupted recovery was accepted.");
        }
        catch (OperationCanceledException) { }
        if (!reachedCopy || Directory.GetDirectories(parent).Length != before)
            throw new InvalidOperationException("Mid-copy interruption did not clean up its stage.");
        // A process interruption may leave a folder behind; startup must reject
        // a persisted marker rather than interpreting a partial DB as usable.
        var incomplete = new AppPaths(Path.Combine(parent, "incomplete-fixture"));
        var marker = Path.Combine(incomplete.DataDirectory, OfflineRecoveryStageService.IncompleteMarkerName);
        File.WriteAllText(marker, "RECOVERY_NOT_READY");
        var blocked = false;
        try { OfflineRecoveryStageService.RequireNoIncompleteRecovery(incomplete); }
        catch (InvalidDataException) { blocked = true; }
        if (!blocked || File.ReadAllText(marker) != "RECOVERY_NOT_READY")
            throw new InvalidOperationException("Incomplete recovery was not blocked.");
        OfflineRecoveryStageService.RequireNoIncompleteRecovery(paths);
        before = Directory.GetDirectories(parent).Length;
        var corrupt = Path.Combine(parent, "corrupt.zip");
        File.WriteAllText(corrupt, "not zip");
        try
        {
            service.Stage(source, corrupt, parent);
            throw new InvalidOperationException("Invalid archive was accepted.");
        }
        catch (InvalidDataException) { }
        if (Directory.GetDirectories(parent).Length != before)
            throw new InvalidOperationException("Failed recovery published a new stage.");
        Console.WriteLine("Offline recovery smoke PASS (new Data only, document relocation, repack, source preservation).");
    }

    public static void MigrationFailure(string root)
    {
        // Derive a real v16-equivalent fixture from the v17 initializer:
        // migration 17 adds only these seven views and its migration record.
        var paths = new AppPaths(Path.Combine(root, "migration-rollback"));
        var db = new SqliteDatabase(paths);
        db.Initialize();
        using (var c = db.OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = """
                DROP VIEW reporting_grid_import;
                DROP VIEW reporting_hourly_power_samples;
                DROP VIEW reporting_daily_power_samples;
                DROP VIEW reporting_battery;
                DROP VIEW reporting_utility_bills;
                DROP VIEW reporting_bill_line_evidence;
                DROP VIEW data_quality_summary;
                DELETE FROM schema_migration WHERE version=17;
                INSERT INTO app_setting(key,value,updated_utc)
                VALUES('migration.witness','preserved','2026-12-19T00:00:00Z');
                CREATE VIEW reporting_battery AS SELECT 1 AS injected_conflict;
                """;
            q.ExecuteNonQuery();
        }
        if (db.ReadExistingSchemaVersion() != 16)
            throw new InvalidOperationException("Migration failure fixture schema mismatch.");
        var backups = new FullBackupService(db, paths);
        var backup = backups.Create("1.0.0-dev.1", "synthetic", "before-migration");
        if (backup.SchemaVersion != 16)
            throw new InvalidOperationException("Pre-migration backup incorrect.");
        // Real backup failure: a database-linked original is not present in
        // the managed folder. Exercise the production gate, not a mock.
        using (var c = db.OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = """
                INSERT INTO utility_bill_document(provider,original_file_name,local_pdf_path,
                    content_sha256,content_length,page_count,parser_version,extracted_text,imported_utc)
                VALUES('TEST','missing-before-migration.txt',$path,'',1,1,'synthetic',NULL,'2026-12-19T00:00:00Z');
                """;
            q.Parameters.AddWithValue("$path", Path.Combine(paths.UtilityBillDirectory, "missing-before-migration.txt"));
            q.ExecuteNonQuery();
        }
        var countBefore = backups.ListLocal().Count;
        try
        {
            ProtectedDatabaseInitialization.Run(db, backups, 16, true, "1.0.0-dev.1", "synthetic", "blocked");
            throw new InvalidOperationException("Migration ran without a verified backup.");
        }
        catch (MigrationBackupException) { }
        if (db.ReadExistingSchemaVersion() != 16 || backups.ListLocal().Count != countBefore ||
            backups.VerifyLocal(backup.Path).Sha256 != backup.Sha256)
            throw new InvalidOperationException("Failed backup modified schema or a prior archive.");
        using (var c = db.OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = "DELETE FROM utility_bill_document WHERE original_file_name='missing-before-migration.txt'; DROP VIEW reporting_battery;";
            q.ExecuteNonQuery();
        }
        // With no injected DDL collision left, the same fixture would migrate
        // successfully if the user-consent gate were accidentally bypassed.
        var denied = false;
        try { ProtectedDatabaseInitialization.Run(db, backups, 16, false, "1.0.0-dev.1", "synthetic", "denied"); }
        catch (InvalidOperationException) { denied = true; }
        if (!denied || db.ReadExistingSchemaVersion() != 16 || backups.ListLocal().Count != countBefore)
            throw new InvalidOperationException("Unapproved migration was not blocked.");
        using (var c = db.OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = "CREATE VIEW reporting_battery AS SELECT 1 AS injected_conflict;";
            q.ExecuteNonQuery();
        }
        try
        {
            ProtectedDatabaseInitialization.Run(db, backups, 16, true, "1.0.0-dev.1", "synthetic", "collision");
            throw new InvalidOperationException("Injected migration collision did not fail.");
        }
        catch (SqliteException) { }
        using (var c = db.OpenConnection())
        using (var q = c.CreateCommand())
        {
            q.CommandText = "SELECT MAX(version) FROM schema_migration;";
            if (Convert.ToInt32(q.ExecuteScalar()) != 16)
                throw new InvalidOperationException("Failed migration recorded as committed.");
            q.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('reporting_grid_import','reporting_hourly_power_samples','reporting_daily_power_samples');";
            if (Convert.ToInt32(q.ExecuteScalar()) != 0)
                throw new InvalidOperationException("Failed migration left partial views.");
            q.CommandText = "SELECT value FROM app_setting WHERE key='migration.witness';";
            if (Convert.ToString(q.ExecuteScalar()) != "preserved")
                throw new InvalidOperationException("Failed migration damaged fixture data.");
            q.CommandText = "DROP VIEW reporting_battery;";
            q.ExecuteNonQuery();
        }
        var migrated = ProtectedDatabaseInitialization.Run(db, backups, 16, true,
            "1.0.0-dev.1", "synthetic", "retry");
        if (migrated is null || migrated.SchemaVersion != 16 ||
            db.ReadExistingSchemaVersion() != 17 ||
            FullBackupService.VerifyArchive(backup.Path).SchemaVersion != 16)
            throw new InvalidOperationException("Migration retry or prior backup failed.");
        Console.WriteLine("Migration protection smoke PASS (real backup failure, consent, v16 rollback, retry).");
    }
}
