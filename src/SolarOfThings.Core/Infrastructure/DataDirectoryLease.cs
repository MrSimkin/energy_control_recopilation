namespace SolarOfThings.Core.Infrastructure;

/// <summary>Exclusive cooperating-process lease. Never removes or replaces the
/// database, and never deletes the lock file (avoids a close/delete race).</summary>
public sealed class DataDirectoryLease : IDisposable
{
    private readonly FileStream _stream;
    private DataDirectoryLease(FileStream stream) => _stream = stream;

    public static DataDirectoryLease Acquire(AppPaths paths)
    {
        var path = Path.Combine(paths.DataDirectory, ".solar-energy-monitor.lock");
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Linked data lock is not supported.");
        return new DataDirectoryLease(new FileStream(path, FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None));
    }
    public void Dispose() => _stream.Dispose();
}
