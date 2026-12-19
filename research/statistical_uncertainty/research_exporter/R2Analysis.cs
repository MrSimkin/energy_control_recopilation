using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace SolarOfThings.ResearchExporter;

internal static class R2Csv
{
    internal static string F(double x) => double.IsFinite(x) ? x.ToString("R", CultureInfo.InvariantCulture) : "";
    internal static string F(double? x) => x.HasValue ? F(x.Value) : "";
    internal static string T(DateTimeOffset t) => t.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
    internal static StreamWriter Writer(string path) => new(path, false, new UTF8Encoding(false));
    internal static void Row(TextWriter w, IEnumerable<string?> fields) =>
        w.WriteLine(string.Join(",", fields.Select(v => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"")));
    internal static DateTimeOffset FloorHour(DateTimeOffset t) =>
        DateTimeOffset.FromUnixTimeSeconds((long)Math.Floor(t.ToUnixTimeSeconds() / 3600.0) * 3600L);
    internal static DateTimeOffset CeilHour(DateTimeOffset t)
    {
        var floor = FloorHour(t);
        return t == floor ? floor : floor.AddHours(1);
    }
}

internal sealed class HourValue
{
    internal double IntegralValueHours;
    internal double CoveredSeconds;
    internal double ConfirmedSeconds;
    internal int Segments;
    internal void Add(double a, double b, double seconds, bool confirmed)
    {
        IntegralValueHours += (a + b) * .5 * seconds / 3600;
        CoveredSeconds += seconds;
        if (confirmed) ConfirmedSeconds += seconds;
        Segments++;
    }
    internal double? Value(bool soc) => CoveredSeconds <= 0 ? null :
        soc ? IntegralValueHours * 3600 / CoveredSeconds : IntegralValueHours / 1000;
}
internal sealed record MetricPoint(DateTimeOffset Time, double? Value, bool Confirmed);
internal sealed class MetricQuality
{
    public long Rows { get; set; }
    public long RejectedRows { get; set; }
    public long DuplicateRows { get; set; }
    public long ConflictingTimestamps { get; set; }
    public long AcceptedLinks { get; set; }
    public long IrregularLinks { get; set; }
    public long InvalidEndpointLinks { get; set; }
    public double CoveredSeconds { get; set; }
}
internal sealed class R2Analysis
{
    internal static readonly string[] Metrics =
        ["grid_import_power_w", "house_load_power_w", "pv_power_w", "battery_power_w", "battery_soc_pct"];
    internal static readonly string[] Outputs =
        ["grid_import_kwh", "house_load_kwh", "pv_kwh", "battery_signed_kwh", "battery_soc_mean_pct"];
    internal readonly Dictionary<string, MetricQuality> Quality = Metrics.ToDictionary(k => k, _ => new MetricQuality());
    internal readonly Dictionary<string, Dictionary<DateTimeOffset, HourValue>> Hours =
        Metrics.ToDictionary(k => k, _ => new Dictionary<DateTimeOffset, HourValue>());
    internal DateTimeOffset First { get; private set; }
    internal DateTimeOffset Last { get; private set; }
    internal long UnparseableTimestamps { get; private set; }
    internal long UnknownMetricRows { get; private set; }

    internal static R2Analysis Read(string csv, string gapsPath)
    {
        var a = new R2Analysis();
        var points = Metrics.ToDictionary(k => k, _ => new SortedDictionary<DateTimeOffset, MetricPoint>());
        using var reader = new TextFieldParser(csv) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
        reader.SetDelimiters(",");
        var header = reader.ReadFields() ?? throw new InvalidDataException("CSV de telemetría vacío.");
        int Id(string name)
        {
            var i = Array.IndexOf(header, name);
            return i >= 0 ? i : throw new InvalidDataException("Columna requerida ausente: " + name);
        }
        var ti=Id("recorded_at_utc"); var ki=Id("metric_key"); var vi=Id("normalized_value");
        var ui=Id("normalized_unit"); var ci=Id("confidence");
        DateTimeOffset? first=null,last=null;
        while (!reader.EndOfData)
        {
            var row=reader.ReadFields();
            if (row is null || row.Length != header.Length) throw new InvalidDataException("Fila CSV de longitud inválida.");
            var key=row[ki];
            if (!points.TryGetValue(key,out var series)) { a.UnknownMetricRows++; continue; }
            var q=a.Quality[key]; q.Rows++;
            if (!DateTimeOffset.TryParse(row[ti], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
            { a.UnparseableTimestamps++; q.RejectedRows++; continue; }
            time=time.ToUniversalTime();
            if (!first.HasValue || time<first.Value) first=time;
            if (!last.HasValue || time>last.Value) last=time;
            var soc=key=="battery_soc_pct"; var signed=key=="battery_power_w";
            var valid=(row[ci] is "CONFIRMED" or "PROBABLE") &&
                row[ui]==(soc?"%":"W") &&
                double.TryParse(row[vi],NumberStyles.Float,CultureInfo.InvariantCulture,out _);
            double value=0;
            if (valid) valid=double.TryParse(row[vi],NumberStyles.Float,CultureInfo.InvariantCulture,out value) &&
                double.IsFinite(value) && (signed || value>=0) && (!soc || value<=100);
            if (!valid) q.RejectedRows++;
            var p=new MetricPoint(time,valid?value:null,row[ci]=="CONFIRMED");
            if (series.TryGetValue(time,out var prev))
            {
                q.DuplicateRows++;
                if (!prev.Value.HasValue || !p.Value.HasValue || prev.Value.Value!=p.Value.Value)
                {
                    q.ConflictingTimestamps++;
                    p=new(time,null,false);
                }
                else p=new(time,p.Value,prev.Confirmed && p.Confirmed);
            }
            series[time]=p;
        }
        if (!first.HasValue || !last.HasValue) throw new InvalidDataException("Sin timestamps de telemetría válidos.");
        a.First=first.Value; a.Last=last.Value;
        using var gaps=R2Csv.Writer(gapsPath);
        R2Csv.Row(gaps,["metric_key","start_utc","end_utc","duration_seconds","reason"]);
        foreach (var key in Metrics)
        {
            var q=a.Quality[key]; MetricPoint? previous=null;
            foreach (var p in points[key].Values)
            {
                if (previous is not null)
                {
                    var seconds=(p.Time-previous.Time).TotalSeconds;
                    string? reason=null;
                    if (!p.Value.HasValue || !previous.Value.HasValue)
                    { q.InvalidEndpointLinks++; reason="INVALID_ENDPOINT"; }
                    else if (seconds<270 || seconds>330)
                    { q.IrregularLinks++; reason="IRREGULAR_4_5_TO_5_5_MIN"; }
                    if (reason is not null)
                        R2Csv.Row(gaps,[key,R2Csv.T(previous.Time),R2Csv.T(p.Time),R2Csv.F(seconds),reason]);
                    else
                    {
                        q.AcceptedLinks++;q.CoveredSeconds+=seconds;
                        AddLink(a.Hours[key],previous,p);
                    }
                }
                previous=p;
            }
        }
        return a;
    }

    internal static void AddLink(Dictionary<DateTimeOffset,HourValue> hours, MetricPoint a, MetricPoint b)
    {
        var whole=(b.Time-a.Time).TotalSeconds;
        if (whole<=0 || !a.Value.HasValue || !b.Value.HasValue) throw new ArgumentException("Link inválido");
        var pos=a.Time;
        while(pos<b.Time)
        {
            var h=R2Csv.FloorHour(pos);var boundary=h.AddHours(1);
            var end=b.Time<boundary?b.Time:boundary;
            var va=a.Value.Value+(b.Value.Value-a.Value.Value)*(pos-a.Time).TotalSeconds/whole;
            var vb=a.Value.Value+(b.Value.Value-a.Value.Value)*(end-a.Time).TotalSeconds/whole;
            if (!hours.TryGetValue(h,out var bin)) hours[h]=bin=new HourValue();
            bin.Add(va,vb,(end-pos).TotalSeconds,a.Confirmed&&b.Confirmed);
            pos=end;
        }
    }

    internal static (double Elevation,double Azimuth) Solar(DateTimeOffset time, SiteLocation site)
    {
        var t=time.UtcDateTime;
        var gamma=2*Math.PI/(DateTime.IsLeapYear(t.Year)?366:365)*(t.DayOfYear-1+(t.TimeOfDay.TotalHours-12)/24);
        var eot=229.18*(.000075+.001868*Math.Cos(gamma)-.032077*Math.Sin(gamma)-.014615*Math.Cos(2*gamma)-.040849*Math.Sin(2*gamma));
        var dec=.006918-.399912*Math.Cos(gamma)+.070257*Math.Sin(gamma)-.006758*Math.Cos(2*gamma)+.000907*Math.Sin(2*gamma)-.002697*Math.Cos(3*gamma)+.00148*Math.Sin(3*gamma);
        var ha=((t.TimeOfDay.TotalMinutes+eot+4*site.Longitude)%1440+1440)%1440/4-180;
        ha*=Math.PI/180;var lat=site.Latitude*Math.PI/180;
        var el=Math.Asin(Math.Clamp(Math.Sin(lat)*Math.Sin(dec)+Math.Cos(lat)*Math.Cos(dec)*Math.Cos(ha),-1,1))*180/Math.PI;
        var az=(Math.Atan2(Math.Sin(ha),Math.Cos(ha)*Math.Sin(lat)-Math.Tan(dec)*Math.Cos(lat))*180/Math.PI+180)%360;
        return (el,az);
    }
    internal IEnumerable<DateTimeOffset> HourStarts()
    {
        for(var h=R2Csv.FloorHour(First); h< R2Csv.CeilHour(Last) || h==R2Csv.FloorHour(First); h=h.AddHours(1))
            yield return h;
    }
    internal void WriteHourly(string path,string geometryPath,TimeZoneInfo zone,SiteLocation site,
        WeatherSeries reanalysis,WeatherSeries historical)
    {
        using var w=R2Csv.Writer(path);using var g=R2Csv.Writer(geometryPath);
        var cols=new List<string?> {"hour_start_utc","hour_end_utc","hour_start_local","local_date","local_hour","day_of_week","is_weekend","solar_elevation_mid_deg","solar_azimuth_mid_north_clockwise_deg"};
        foreach(var metric in Outputs) cols.AddRange([metric,metric+"_covered_seconds",metric+"_confirmed_seconds",metric+"_coverage_fraction"]);
        cols.AddRange(reanalysis.Variables.Select(x=>"reanalysis_end_"+x));
        cols.AddRange(historical.Variables.Select(x=>"historical_forecast_end_"+x));
        R2Csv.Row(w,cols);
        R2Csv.Row(g,["hour_start_utc","midpoint_utc","solar_elevation_deg","solar_azimuth_north_clockwise_deg"]);
        foreach(var h in HourStarts())
        {
            var end=h.AddHours(1);var local=TimeZoneInfo.ConvertTime(h,zone);
            var mid=h.AddMinutes(30);var sun=Solar(mid,site);
            var fields=new List<string?>{R2Csv.T(h),R2Csv.T(end),local.ToString("O",CultureInfo.InvariantCulture),local.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),local.Hour.ToString(CultureInfo.InvariantCulture),local.DayOfWeek.ToString(),(local.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)?"1":"0",R2Csv.F(sun.Elevation),R2Csv.F(sun.Azimuth)};
            for(var i=0;i<Metrics.Length;i++)
            {
                Hours[Metrics[i]].TryGetValue(h,out var bin);
                fields.AddRange([R2Csv.F(bin?.Value(i==4)),R2Csv.F(bin?.CoveredSeconds??0),R2Csv.F(bin?.ConfirmedSeconds??0),R2Csv.F((bin?.CoveredSeconds??0)/3600)]);
            }
            fields.AddRange(reanalysis.At(end).Select(R2Csv.F));
            fields.AddRange(historical.At(end).Select(R2Csv.F));
            R2Csv.Row(w,fields);
            R2Csv.Row(g,[R2Csv.T(h),R2Csv.T(mid),R2Csv.F(sun.Elevation),R2Csv.F(sun.Azimuth)]);
        }
    }
}
