using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SolarOfThings.ResearchExporter;

internal sealed class WeatherSeries(string name, string[] variables)
{
    internal string Name { get; } = name;
    internal string[] Variables { get; } = variables;
    internal Dictionary<string,string> Units { get; } = new(StringComparer.Ordinal);
    internal Dictionary<long,double?[]> Values { get; } = new();
    internal double?[] At(DateTimeOffset utc) => Values.TryGetValue(utc.ToUnixTimeSeconds(),out var v)?v:new double?[Variables.Length];

    internal Dictionary<string,int> Coverage(DateTimeOffset start,DateTimeOffset end)
    {
        var c=Variables.ToDictionary(x=>x,_=>0,StringComparer.Ordinal);
        for(var h=start;h<=end;h=h.AddHours(1))
        {
            var v=At(h);
            for(int i=0;i<v.Length;i++) if(v[i].HasValue)c[Variables[i]]++;
        }
        return c;
    }
    internal long Write(string path,DateTimeOffset start,DateTimeOffset end)
    {
        using var w=R2Csv.Writer(path);
        R2Csv.Row(w,new[]{"valid_time_utc"}.Concat(Variables));
        long n=0;
        for(var h=start;h<=end;h=h.AddHours(1))
        {
            R2Csv.Row(w,new[]{R2Csv.T(h)}.Concat(At(h).Select(R2Csv.F)));
            n++;
        }
        return n;
    }
}

internal sealed record WeatherSource(string Name,string Endpoint,string Model,string[] Variables,int DelayDays);
internal sealed record WeatherBatch(string Source,string Model,string From,string To,string Status,
    string? RetrievedUtc,bool FromCache,int ReturnedHours,
    Dictionary<string,int>? NonNullCounts,Dictionary<string,string>? Units,
    double? GridLatitude,double? GridLongitude,double? GridElevation,string? Error);
internal sealed record WeatherCacheEnvelope(string RetrievedUtc,string Payload);
internal sealed record WeatherParse(Dictionary<long,double?[]> Values,Dictionary<string,string> Units,
    Dictionary<string,int> Counts,double? GridLatitude,double? GridLongitude,double? GridElevation);
internal sealed class R2WeatherResult
{
    internal WeatherSeries Reanalysis {get;}
    internal WeatherSeries Historical {get;}
    internal WeatherSeries Previous {get;}
    internal List<WeatherBatch> Batches {get;}=[];
    internal DateTimeOffset Start {get;}
    internal DateTimeOffset End {get;}
    internal int ExpectedHours => checked((int)(End-Start).TotalHours+1);
    internal R2WeatherResult(DateTimeOffset first,DateTimeOffset last,WeatherSource[] sources)
    {
        Start=R2Csv.FloorHour(first);End=R2Csv.CeilHour(last);
        Reanalysis=new(sources[0].Name,sources[0].Variables);
        Historical=new(sources[1].Name,sources[1].Variables);
        Previous=new(sources[2].Name,sources[2].Variables);
    }
    internal IEnumerable<WeatherSeries> Series => [Reanalysis,Historical,Previous];
    internal string Status
    {
        get
        {
            // Deliberately strict: not even an HTTP 200 implies completeness.
            var all=Series.ToArray();
            return all.All(s=>s.Coverage(Start,End).Values.All(n=>n==ExpectedHours)) ? "COMPLETE" :
                all.Any(s=>s.Values.Values.Any(v=>v.Any(x=>x.HasValue))) ? "PARTIAL" : "UNAVAILABLE";
        }
    }
}

internal static class R2Weather
{
    internal const string Provider="Open-Meteo";
    internal static readonly string[] Common =
    [
        "temperature_2m","relative_humidity_2m","dew_point_2m","surface_pressure","pressure_msl",
        "cloud_cover","cloud_cover_low","cloud_cover_mid","cloud_cover_high",
        "wind_speed_10m","wind_direction_10m","precipitation","rain",
        "shortwave_radiation","direct_radiation","diffuse_radiation","direct_normal_irradiance"
    ];
    internal static readonly string[] LeadVariables =
    [
        "temperature_2m","relative_humidity_2m","pressure_msl","cloud_cover",
        "wind_speed_10m","precipitation","shortwave_radiation","direct_radiation",
        "diffuse_radiation","direct_normal_irradiance"
    ];
    internal static readonly WeatherSource[] Sources =
    [
        new("reanalysis","https://archive-api.open-meteo.com/v1/archive","era5",Common,6),
        new("historical_forecast","https://historical-forecast-api.open-meteo.com/v1/forecast","ecmwf_ifs025",Common.Concat(["apparent_temperature","wind_gusts_10m"]).ToArray(),1),
        new("previous_runs","https://previous-runs-api.open-meteo.com/v1/forecast","ecmwf_ifs025",
            Enumerable.Range(1,7).SelectMany(d=>LeadVariables.Select(v=>v+"_previous_day"+d.ToString(CultureInfo.InvariantCulture))).ToArray(),1)
    ];
    internal static string D(DateOnly d)=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    internal static Uri RequestUri(WeatherSource source,SiteLocation site,DateOnly start,DateOnly end)
    {
        site.Validate();
        return new Uri(source.Endpoint+"?latitude="+R2Csv.F(site.Latitude)+"&longitude="+R2Csv.F(site.Longitude)+
            "&start_date="+D(start)+"&end_date="+D(end)+"&models="+Uri.EscapeDataString(source.Model)+
            "&hourly="+Uri.EscapeDataString(string.Join(",",source.Variables))+
            "&timezone=GMT&timeformat=unixtime&temperature_unit=celsius&wind_speed_unit=ms&precipitation_unit=mm");
    }
    private static double? Number(JsonElement obj,string key) =>
        obj.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.Number&&v.TryGetDouble(out var d)&&double.IsFinite(d)?d:null;
    internal static WeatherParse Parse(string payload,WeatherSource source,DateOnly start,DateOnly end)
    {
        using var doc=JsonDocument.Parse(payload);
        var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object ||
            (root.TryGetProperty("error",out var err)&&err.ValueKind==JsonValueKind.True))
            throw new InvalidDataException("Respuesta de API no válida.");
        if(!root.TryGetProperty("utc_offset_seconds",out var off)||off.ValueKind!=JsonValueKind.Number||!off.TryGetInt32(out var offset)||offset!=0)
            throw new InvalidDataException("Se esperaba offset UTC cero.");
        if(!root.TryGetProperty("hourly",out var hourly)||hourly.ValueKind!=JsonValueKind.Object||!hourly.TryGetProperty("time",out var times)||
            times.ValueKind!=JsonValueKind.Array||times.GetArrayLength()==0)
            throw new InvalidDataException("Respuesta sin horas.");
        var n=times.GetArrayLength();
        var values=new Dictionary<long,double?[]>();
        var units=new Dictionary<string,string>(StringComparer.Ordinal);
        var counts=source.Variables.ToDictionary(x=>x,_=>0,StringComparer.Ordinal);
        var cols=new JsonElement?[source.Variables.Length];
        root.TryGetProperty("hourly_units",out var unitObj);
        for(int i=0;i<source.Variables.Length;i++)
        {
            var v=source.Variables[i];
            if(hourly.TryGetProperty(v,out var arr)&&arr.ValueKind==JsonValueKind.Array&&arr.GetArrayLength()==n&&
               unitObj.ValueKind==JsonValueKind.Object&&unitObj.TryGetProperty(v,out var u)&&u.ValueKind==JsonValueKind.String&&
               !string.IsNullOrWhiteSpace(u.GetString()))
            {
                cols[i]=arr;units[v]=u.GetString()!;
            }
        }
        var lo=new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue,DateTimeKind.Utc)).ToUnixTimeSeconds();
        var hi=new DateTimeOffset(end.AddDays(1).ToDateTime(TimeOnly.MinValue,DateTimeKind.Utc)).ToUnixTimeSeconds();
        long previous=long.MinValue;
        for(int j=0;j<n;j++)
        {
            if(times[j].ValueKind!=JsonValueKind.Number||!times[j].TryGetInt64(out var sec)||sec%3600!=0||sec<=previous)
                throw new InvalidDataException("Eje horario no UTC, duplicado o desordenado.");
            previous=sec;
            if(sec<lo||sec>=hi)continue;
            var row=new double?[cols.Length];
            for(int i=0;i<cols.Length;i++)
                if(cols[i] is JsonElement a && a[j].ValueKind==JsonValueKind.Number && a[j].TryGetDouble(out var d)&&double.IsFinite(d))
                {row[i]=d;counts[source.Variables[i]]++;}
            values.Add(sec,row);
        }
        return new(values,units,counts,Number(root,"latitude"),Number(root,"longitude"),Number(root,"elevation"));
    }

    internal static string CacheKey(Uri uri)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri))).ToLowerInvariant();
    private static bool Complete(WeatherParse parsed,WeatherSource src,DateOnly start,DateOnly end) =>
        parsed.Counts.Values.All(n=>n==(end.DayNumber-start.DayNumber+1)*24);
    internal static async Task<R2WeatherResult> DownloadAsync(DateTimeOffset first,DateTimeOffset last,SiteLocation site,
        string cacheRoot,HttpClient http,IProgress<ExportProgress>? progress,CancellationToken ct=default)
    {
        site.Validate();
        Directory.CreateDirectory(cacheRoot);
        var result=new R2WeatherResult(first,last,Sources);
        var from=DateOnly.FromDateTime(result.Start.UtcDateTime);
        var to=DateOnly.FromDateTime(result.End.UtcDateTime);
        var now=DateTimeOffset.UtcNow;
        var today=DateOnly.FromDateTime(now.UtcDateTime);
        var series=result.Series.ToArray();
        var work=new List<(int Index,DateOnly Start,DateOnly End)>();
        for(int i=0;i<Sources.Length;i++)
        {
            var max=today.AddDays(-Sources[i].DelayDays);
            var final=to<max?to:max;
            if(final<from)continue;
            // Stable whole-calendar-month requests permit reuse when the DB grows.
            for(var start=new DateOnly(from.Year,from.Month,1);start<=final;start=start.AddMonths(1))
            {
                var monthEnd=start.AddMonths(1).AddDays(-1);
                var end=monthEnd<final?monthEnd:final;
                work.Add((i,start,end));
            }
        }
        int done=0;var consecutive=new int[Sources.Length];var blocked=new bool[Sources.Length];bool rateLimited=false;
        foreach(var item in work)
        {
            ct.ThrowIfCancellationRequested();
            var src=Sources[item.Index];var dest=series[item.Index];
            var start=item.Start;var end=item.End;
            progress?.Report(new ExportProgress(3,52+34.0*done/Math.Max(1,work.Count),
                "Meteorología "+src.Name+" "+D(start)+" a "+D(end)+" ("+(done+1)+"/"+work.Count+")"));
            done++;
            if(rateLimited||blocked[item.Index])
            {
                result.Batches.Add(new(src.Name,src.Model,D(start),D(end),"SKIPPED",null,false,0,null,null,null,null,null,
                    rateLimited?"RATE_LIMIT":"SOURCE_REPEATED_ERROR"));continue;
            }
            var uri=RequestUri(src,site,start,end);
            var path=Path.Combine(cacheRoot,CacheKey(uri)+".json");
            WeatherParse? parsed=null;string? retrieved=null;bool cached=false;
            try
            {
                if(File.Exists(path))
                {
                    try
                    {
                        var env=JsonSerializer.Deserialize<WeatherCacheEnvelope>(File.ReadAllText(path));
                        if(env is not null&&DateTimeOffset.TryParse(env.RetrievedUtc,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out var fetch))
                        {
                            var candidate=Parse(env.Payload,src,start,end);
                            var ttl=Complete(candidate,src,start,end)&&end<today.AddDays(-10)?TimeSpan.FromDays(30):TimeSpan.FromHours(24);
                            if(now>=fetch&&now-fetch<=ttl)
                            {parsed=candidate;retrieved=env.RetrievedUtc;cached=true;}
                        }
                    }
                    catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException)
                    { /* invalid cache is never trusted */ }
                }
                if(parsed is null)
                {
                    using var response=await http.GetAsync(uri,ct).ConfigureAwait(false);
                    if(!response.IsSuccessStatusCode)
                    {
                        if(response.StatusCode==(HttpStatusCode)429)rateLimited=true;
                        throw new HttpRequestException("HTTP "+(int)response.StatusCode,null,response.StatusCode);
                    }
                    var raw=await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    parsed=Parse(raw,src,start,end);retrieved=R2Csv.T(DateTimeOffset.UtcNow);
                    var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try
                    {
                        File.WriteAllText(tmp,JsonSerializer.Serialize(new WeatherCacheEnvelope(retrieved,raw)));
                        File.Move(tmp,path,true);
                    }
                    catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { /* export remains usable */ }
                    finally {try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
                }
                // Reject incompatible units instead of mixing them between chunks.
                foreach(var (key,unit) in parsed.Units)
                    if(dest.Units.TryGetValue(key,out var existing)&&existing!=unit)
                        throw new InvalidDataException("Unidad inconsistente para "+key);
                foreach(var (key,unit) in parsed.Units)dest.Units[key]=unit;
                foreach(var (t,row) in parsed.Values)
                {
                    if(t>=result.Start.ToUnixTimeSeconds()&&t<=result.End.ToUnixTimeSeconds())
                        dest.Values[t]=row;
                }
                consecutive[item.Index]=0;
                result.Batches.Add(new(src.Name,src.Model,D(start),D(end),
                    Complete(parsed,src,start,end)?"COMPLETE":"PARTIAL",retrieved,cached,parsed.Values.Count,
                    parsed.Counts,parsed.Units,parsed.GridLatitude,parsed.GridLongitude,parsed.GridElevation,null));
            }
            catch(Exception ex) when(!ct.IsCancellationRequested&&(ex is HttpRequestException or TaskCanceledException or IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException))
            {
                // Do not emit request URI, coordinates, local paths or remote body in error logs.
                var error=ex is HttpRequestException h&&h.StatusCode.HasValue?"HTTP_"+(int)h.StatusCode.Value:ex.GetType().Name;
                consecutive[item.Index]++;
                if(consecutive[item.Index]>=2)blocked[item.Index]=true;
                result.Batches.Add(new(src.Name,src.Model,D(start),D(end),"ERROR",null,false,0,null,null,null,null,null,error));
            }
        }
        return result;
    }
}
