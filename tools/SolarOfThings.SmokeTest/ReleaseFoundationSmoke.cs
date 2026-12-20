using Microsoft.Data.Sqlite;
using SolarOfThings.Core.Data;
using SolarOfThings.Core.Infrastructure;

internal static class ReleaseFoundationSmoke
{
    public static void Run(string root)
    {
        var area = Path.Combine(root, "release-foundation");
        var app = Path.Combine(area, "app");
        Directory.CreateDirectory(app);
        var marker = Path.Combine(app, AppPaths.DistributionModeFileName);
        var config = Path.Combine(app, AppPaths.DataPathConfigFileName);
        var env = AppPaths.DataDirectoryEnvironmentVariable;
        var original = Environment.GetEnvironmentVariable(env);
        Environment.SetEnvironmentVariable(env, null);
        try
        {
            void Reject(Action a)
            {
                try { a(); }
                catch (Exception ex) when (ex is IOException || ex is InvalidOperationException ||
                    ex is SqliteException || ex is ArgumentException || ex is InvalidDataException) { return; }
                throw new InvalidOperationException("Unsafe release foundation case accepted.");
            }
            var sibling = Path.Combine(area, "SolarEnergyMonitor-Build-999999-win-x64", "Data");
            Directory.CreateDirectory(sibling);
            File.WriteAllText(Path.Combine(sibling, "energy.db"), "do not copy");
            File.WriteAllText(marker, "portable");
            var portable = new AppPaths(applicationDirectoryOverride: app);
            if (portable.Mode != DistributionMode.Portable ||
                portable.DataDirectory != Path.Combine(app, "Data") ||
                File.Exists(portable.DatabasePath))
                throw new InvalidOperationException("Portable path or bootstrap regression.");
            var existing = Path.Combine(area, "existing");
            Directory.CreateDirectory(existing);
            File.WriteAllText(marker, "installed");
            File.WriteAllText(config, existing);
            var installed = new AppPaths(applicationDirectoryOverride: app);
            if (installed.Mode != DistributionMode.Installed || installed.DataDirectory != existing)
                throw new InvalidOperationException("Existing Data was not preserved.");
            File.WriteAllText(marker, "qa");
            if (new AppPaths(applicationDirectoryOverride: app).Mode != DistributionMode.Qa)
                throw new InvalidOperationException("Explicit QA mode lost.");
            File.WriteAllText(marker, "unknown");
            Reject(() => new AppPaths(applicationDirectoryOverride: app));
            File.WriteAllText(marker, "installed");
            File.WriteAllText(config, " ");
            Reject(() => new AppPaths(applicationDirectoryOverride: app));
            File.WriteAllText(config, Path.Combine(area, "missing"));
            Reject(() => new AppPaths(applicationDirectoryOverride: app));
            File.WriteAllText(config, app);
            Reject(() => new AppPaths(applicationDirectoryOverride: app));
            File.WriteAllText(config, existing);
            using (var lease = DataDirectoryLease.Acquire(installed))
                Reject(() => DataDirectoryLease.Acquire(installed).Dispose());
            using (var lease = DataDirectoryLease.Acquire(installed)) { }
            var db = new SqliteDatabase(installed);
            Reject(() => db.ReadExistingSchemaVersion());
            if (File.Exists(installed.DatabasePath))
                throw new InvalidOperationException("Read-only probe created a database.");
            db.Initialize();
            if (db.ReadExistingSchemaVersion() != SqliteDatabase.CurrentSchemaVersion)
                throw new InvalidOperationException("Valid schema probe failed.");
            var corruptPaths = new AppPaths(Path.Combine(area, "corrupt"));
            File.WriteAllText(corruptPaths.DatabasePath, "not sqlite");
            var bytes = File.ReadAllBytes(corruptPaths.DatabasePath);
            Reject(() => new SqliteDatabase(corruptPaths).Initialize());
            if (!bytes.SequenceEqual(File.ReadAllBytes(corruptPaths.DatabasePath)))
                throw new InvalidOperationException("Corrupt DB changed during rejection.");
            var futurePaths = new AppPaths(Path.Combine(area, "future"));
            var future = new SqliteDatabase(futurePaths);
            future.Initialize();
            using (var connection = future.OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO schema_migration(version,applied_utc,description) VALUES(999,'synthetic','future');";
                command.ExecuteNonQuery();
            }
            SqliteConnection.ClearAllPools();
            var before = File.ReadAllBytes(futurePaths.DatabasePath);
            Reject(() => future.Initialize());
            if (!before.SequenceEqual(File.ReadAllBytes(futurePaths.DatabasePath)))
                throw new InvalidOperationException("Future schema DB changed during rejection.");
            var pending = Path.Combine(installed.RootDirectory, "pending-data-import.json");
            File.WriteAllText(pending, "preserve");
            Reject(() => DataImportService.RequireNoPendingImport(installed));
            if (File.ReadAllText(pending) != "preserve")
                throw new InvalidOperationException("Pending import marker changed.");
            File.Delete(pending);
            OfflineRecoverySmoke.MigrationFailure(root);
            Console.WriteLine("Release foundations smoke PASS (synthetic paths/lease/schema/import guard).");
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Environment.SetEnvironmentVariable(env, original);
        }
    }
}
