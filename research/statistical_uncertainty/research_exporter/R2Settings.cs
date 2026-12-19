using System.Globalization;
using System.IO;
using System.Text.Json;

namespace SolarOfThings.ResearchExporter;

internal sealed record SiteLocation(double Latitude, double Longitude, double? TiltDegrees = null,
    double? AzimuthNorthClockwiseDegrees = null, string PanelContext = "", string CoordinateSource = "manual", string CoordinatePrecision = "user_supplied")
{
    public void Validate()
    {
        if (!double.IsFinite(Latitude) || Latitude < -90 || Latitude > 90 ||
            !double.IsFinite(Longitude) || Longitude < -180 || Longitude > 180)
            throw new ArgumentException("Coordenadas WGS84 inválidas.");
        if (TiltDegrees is double tilt && (!double.IsFinite(tilt) || tilt < 0 || tilt > 90))
            throw new ArgumentException("Inclinación fuera de 0–90°.");
        if (AzimuthNorthClockwiseDegrees is double az && (!double.IsFinite(az) || az < 0 || az >= 360))
            throw new ArgumentException("Azimut fuera de 0–359,999° (norte=0).");
    }
}

internal sealed record R2Settings(string DatabasePath = "", string OutputFolder = "",
    bool IncludeWeather = true, SiteLocation? Site = null, string AddressQuery = "")
{
    internal static string LocalRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SolarOfThings", "ResearchExporter");

    internal static R2Settings Load(string root, out bool failed)
    {
        failed = false;
        var path = Path.Combine(root, "settings-v2.json");
        if (!File.Exists(path)) return new();
        try
        {
            var s = JsonSerializer.Deserialize<R2Settings>(File.ReadAllText(path)) ?? new();
            s.Site?.Validate();
            return s;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            failed = true;
            return new();
        }
    }

    internal void Save(string root)
    {
        Site?.Validate();
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "settings-v2.json");
        var tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, overwrite: true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    internal static double ParseNumber(string text, string field)
    {
        const NumberStyles style = NumberStyles.Float;
        if ((double.TryParse(text.Trim(), style, CultureInfo.InvariantCulture, out var n) ||
             double.TryParse(text.Trim(), style, CultureInfo.CurrentCulture, out n) ||
             double.TryParse(text.Trim().Replace(',', '.'), style, CultureInfo.InvariantCulture, out n)) &&
             double.IsFinite(n)) return n;
        throw new ArgumentException("Valor inválido: " + field);
    }
}
