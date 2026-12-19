using System.Reflection;

namespace SolarOfThings.App;

internal static class ProductInfo
{
    private static Assembly EntryAssembly => Assembly.GetEntryAssembly() ?? typeof(ProductInfo).Assembly;

    public static string ProductVersion => InformationalVersion.Split('+')[0];

    public static string InformationalVersion =>
        EntryAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion
        ?? (EntryAssembly.GetName().Version?.ToString(3) ?? "unknown") + "+build.local.dev";

    public static string BuildNumber
    {
        get
        {
            var info = InformationalVersion;
            const string marker = "+build.";
            var start = info.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return "local";

            start += marker.Length;
            var end = info.IndexOf('.', start);
            return end > start ? info[start..end] : info[start..];
        }
    }

    public static string SourceRevision
    {
        get
        {
            var info = InformationalVersion;
            const string marker = "+build.";
            var start = info.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
                return "dev";

            start += marker.Length;
            var separator = info.IndexOf('.', start);
            if (separator < 0 || separator + 1 >= info.Length)
                return "dev";

            var revision = info[(separator + 1)..];
            return revision.Length > 8 ? revision[..8] : revision;
        }
    }

    public static string Display =>
        $"v{ProductVersion} · Build {BuildNumber} · {SourceRevision}";

    public static string ReleaseNotes(bool spanish) => spanish
        ? $"""
            {Display}

            Preparación de producto v1.0 (desarrollo).
            • Versionado unificado y separación de instalaciones QA, portable y permanente.
            • Protección de acceso a los datos y comprobación previa del esquema.
            • La importación antigua por reemplazo de carpeta está suspendida hasta verificar recuperación segura.
            • Instalador permanente, actualizador y validación final pendientes.
            No es una versión estable ni una aceptación estadística.
            """
        : $"""
            {Display}

            v1.0 product preparation (development).
            • Unified versioning and separate QA, portable and installed modes.
            • Data access protection and schema preflight.
            • Legacy folder-replacement import is suspended pending verified safe recovery.
            • Permanent installer, updater and final acceptance pending.
            Not a stable release or statistical acceptance.
            """;
}
