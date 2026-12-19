namespace SolarOfThings.Core.Infrastructure;

public enum DistributionMode { Qa, Installed, Portable, Test }

public sealed class AppPaths
{
    public const string ProductFolderName = "SolarEnergyMonitor";
    public const string DataDirectoryEnvironmentVariable = "SOLAR_ENERGY_MONITOR_DATA_DIR";
    public const string DataPathConfigFileName = "data-path.txt";
    public const string DistributionModeFileName = "distribution.mode";
    public const string QaDefaultDataDirectory = @"D:\SolarEnergyMonitorTest\Data";

    public AppPaths(string? rootOverride = null, string? dataDirectoryOverride = null,
        string? applicationDirectoryOverride = null)
    {
        if (!string.IsNullOrWhiteSpace(rootOverride))
        {
            Mode = DistributionMode.Test;
            RootDirectory = Path.GetFullPath(rootOverride);
            DataDirectory = Path.Combine(RootDirectory, "Data");
            BackupDirectory = Path.Combine(RootDirectory, "Backups");
            LogDirectory = Path.Combine(RootDirectory, "Logs");
        }
        else
        {
            var appDirectory = Path.GetFullPath(applicationDirectoryOverride ?? AppContext.BaseDirectory);
            Mode = ReadMode(appDirectory);
            DataDirectory = ResolveDataDirectory(appDirectory, Mode, dataDirectoryOverride);
            RootDirectory = Directory.GetParent(DataDirectory)?.FullName
                ?? throw new InvalidOperationException("Data must not be a volume root.");
            BackupDirectory = Path.Combine(DataDirectory, "Backups");
            LogDirectory = Path.Combine(DataDirectory, "Logs");
        }

        // No implicit bootstrap/copy of a sibling installation or live SQLite files.
        TariffDirectory = Path.Combine(DataDirectory, "Tariffs");
        TariffEnelDirectory = Path.Combine(TariffDirectory, "Enel");
        TariffEnelIncomingDirectory = Path.Combine(TariffEnelDirectory, "_incoming");
        UtilityBillDirectory = Path.Combine(DataDirectory, "Bills");
        UtilityBillEnelDirectory = Path.Combine(UtilityBillDirectory, "Enel");

        foreach (var directory in new[] { RootDirectory, DataDirectory, BackupDirectory,
            LogDirectory, TariffEnelIncomingDirectory, UtilityBillEnelDirectory })
            Directory.CreateDirectory(directory);
    }

    public DistributionMode Mode { get; }
    public string RootDirectory { get; }
    public string DataDirectory { get; }
    public string BackupDirectory { get; }
    public string LogDirectory { get; }
    public string TariffDirectory { get; }
    public string TariffEnelDirectory { get; }
    public string TariffEnelIncomingDirectory { get; }
    public string UtilityBillDirectory { get; }
    public string UtilityBillEnelDirectory { get; }
    public string DatabasePath => Path.Combine(DataDirectory, "energy.db");

    private static DistributionMode ReadMode(string appDirectory)
    {
        var marker = Path.Combine(appDirectory, DistributionModeFileName);
        if (!File.Exists(marker))
            return DistributionMode.Installed; // unmarked binaries never default to QA
        return File.ReadAllText(marker).Trim().ToLowerInvariant() switch
        {
            "qa" => DistributionMode.Qa,
            "installed" => DistributionMode.Installed,
            "portable" => DistributionMode.Portable,
            _ => throw new InvalidDataException("Unknown distribution.mode.")
        };
    }

    private static string ResolveDataDirectory(string appDirectory, DistributionMode mode,
        string? explicitOverride)
    {
        var candidate = Normalize(explicitOverride) ??
            Normalize(Environment.GetEnvironmentVariable(DataDirectoryEnvironmentVariable));
        var configPath = Path.Combine(appDirectory, DataPathConfigFileName);
        if (candidate is not null && !Path.IsPathFullyQualified(candidate))
            throw new InvalidDataException("Explicit data path must be absolute.");
        if (candidate is null && File.Exists(configPath))
        {
            candidate = Normalize(File.ReadLines(configPath).Select(x => x.Trim())
                .FirstOrDefault(x => x.Length > 0 && !x.StartsWith('#')))
                ?? throw new InvalidDataException("Empty data-path.txt.");
            candidate = Path.GetFullPath(candidate, appDirectory);
        }
        if (candidate is not null)
        {
            candidate = Path.GetFullPath(candidate);
            if (!Directory.Exists(candidate))
                throw new DirectoryNotFoundException("Configured data directory does not exist. No new database was created.");
        }
        else if (mode == DistributionMode.Qa && OperatingSystem.IsWindows())
            candidate = QaDefaultDataDirectory;
        else if (mode == DistributionMode.Portable)
            candidate = Path.Combine(appDirectory, "Data");
        else
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local))
                throw new InvalidOperationException("Local application data directory is unavailable.");
            candidate = Path.Combine(local, ProductFolderName, "Data");
        }

        var data = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate));
        var app = Path.TrimEndingDirectorySeparator(appDirectory);
        if (Path.GetPathRoot(data) == data)
            throw new InvalidDataException("Data must not be a volume root.");
        if (IsSameOrBelow(app, data) ||
            (IsSameOrBelow(data, app) &&
            !(mode == DistributionMode.Portable &&
                string.Equals(data, Path.Combine(app, "Data"), StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException("Data and executable directories overlap.");

        RejectReparseAncestors(data);
        // Reject a linked database as well; same physical database must not be
        // opened through a different configured directory/alias.
        var db = Path.Combine(data, "energy.db");
        if (File.Exists(db) && (File.GetAttributes(db) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("A linked database is not supported.");
        return data;
    }

    private static bool IsSameOrBelow(string path, string parent) =>
        string.Equals(path, parent, StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static void RejectReparseAncestors(string path)
    {
        for (DirectoryInfo? item = new(path); item is not null; item = item.Parent)
            if (item.Exists && (item.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Linked/reparse data directories are not supported.");
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null :
        Environment.ExpandEnvironmentVariables(value.Trim().Trim('"'));
}
