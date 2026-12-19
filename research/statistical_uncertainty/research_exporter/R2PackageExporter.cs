using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SolarOfThings.ResearchExporter;

internal sealed record R2ExportResult(string ZipPath,string WeatherStatus);
internal sealed class InlineProgress<T>(Action<T> report):IProgress<T>
{
    public void Report(T value)=>report(value);
}
internal static class R2PackageExporter
{
    internal const string Version="research-exporter.v2.0.1";
    private static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true};

    internal static async Task<R2ExportResult> ExportAsync(R2Settings options,IProgress<ExportProgress>? progress)
    {
        if(!options.IncludeWeather)
        {
            var r=ResearchPackageExporter.Export(options.DatabasePath,options.OutputFolder,
                new InlineProgress<ExportProgress>(p=>progress?.Report(p)));
            return new(r.ZipPath,"NOT_REQUESTED");
        }
        var site=options.Site??throw new ArgumentException("Indica la ubicación exacta de la instalación.");
        site.Validate();
        Directory.CreateDirectory(options.OutputFolder);
        var work=Path.Combine(Path.GetTempPath(),"SolarOfThingsResearchR2",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            var legacy=ResearchPackageExporter.Export(options.DatabasePath,work,
                new InlineProgress<ExportProgress>(p=>progress?.Report(new ExportProgress(
                    p.Step<=1?1:2,p.Percent*.45,"R1 · "+p.Message))));
            using var client=new HttpClient(){Timeout=TimeSpan.FromSeconds(40)};
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SolarOfThings-ResearchExporter/2.0");
            return await EnrichAsync(legacy.ZipPath,options.OutputFolder,site,
                Path.Combine(R2Settings.LocalRoot,"weather-cache-v2"),client,progress).ConfigureAwait(false);
        }
        finally{Clean(work);}
    }

    internal static async Task<R2ExportResult> EnrichAsync(string legacyZip,string outputFolder,SiteLocation site,
        string cacheRoot,HttpClient http,IProgress<ExportProgress>? progress)
    {
        site.Validate();
        Directory.CreateDirectory(outputFolder);
        var temp=Path.Combine(Path.GetTempPath(),"SolarOfThingsResearchR2",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string? partial=null;
        try
        {
            // Only the package created by our own R1 writer (or synthetic self-test) is enriched.
            ZipFile.ExtractToDirectory(legacyZip,temp);
            var manifestPath=Path.Combine(temp,"manifest.json");
            var manifest=JsonNode.Parse(File.ReadAllText(manifestPath))?.AsObject()
                ??throw new InvalidDataException("Manifiesto R1 ausente.");
            VerifyManifest(temp,manifest);
            progress?.Report(new ExportProgress(3,48,"Control de calidad e integración temporal"));
            var analysis=R2Analysis.Read(Path.Combine(temp,"normalized_metrics.csv"),Path.Combine(temp,"quality_gaps.csv"));
            var zoneId=manifest["timezone"]?.GetValue<string>()??throw new InvalidDataException("Zona horaria ausente.");
            var zone=ResolveTimeZone(zoneId);

            var weather=await R2Weather.DownloadAsync(analysis.First,analysis.Last,site,cacheRoot,http,progress).ConfigureAwait(false);
            progress?.Report(new ExportProgress(4,88,"Integrando geometría solar, clima y telemetría horaria"));
            var rowCounts=manifest["row_counts"]?.AsObject()??new JsonObject();
            if(manifest["row_counts"] is null)manifest["row_counts"]=rowCounts;
            foreach(var s in weather.Series)
                rowCounts["weather_"+s.Name]=s.Write(Path.Combine(temp,"weather_"+s.Name+".csv"),weather.Start,weather.End);
            analysis.WriteHourly(Path.Combine(temp,"analytical_hourly.csv"),Path.Combine(temp,"solar_geometry.csv"),zone,site,weather.Reanalysis,weather.Historical);
            var hours=analysis.HourStarts().Count();
            rowCounts["analytical_hourly"]=hours;
            rowCounts["solar_geometry"]=hours;
            // Exact private site coordinates are deliberately included in the owner-only package.
            WriteJson(Path.Combine(temp,"site_metadata.json"),new {
                site="research-site-1",coordinate_system="WGS84",latitude=site.Latitude,longitude=site.Longitude,
                panel_tilt_degrees=site.TiltDegrees,panel_azimuth_north_clockwise_degrees=site.AzimuthNorthClockwiseDegrees,
                panel_context=site.PanelContext,timezone=zoneId,
                exact_coordinates_owner_authorized=true,coordinate_source=site.CoordinateSource,coordinate_precision=site.CoordinatePrecision,
                caveat="Owner-authorized site coordinates; address-level geocoding is not a verified panel position. Weather model grid is not on-panel irradiance. No orientation or shading inferred."
            });
            var sources=R2Weather.Sources.Select(s=>new{
                source=s.Name,endpoint=s.Endpoint,model=s.Model,variables=s.Variables,
                cutoff_days_before_utc_today=s.DelayDays,
                units=weather.Series.Single(x=>x.Name==s.Name).Units
            }).ToArray();
            WriteJson(Path.Combine(temp,"weather_sources.json"),new{
                provider=R2Weather.Provider,attribution="Weather data by Open-Meteo.com; ERA5 by Copernicus Climate Change Service; ECMWF IFS forecast model.",
                references=new[]{"https://open-meteo.com/en/docs/historical-weather-api","https://open-meteo.com/en/docs/historical-forecast-api","https://open-meteo.com/en/docs/previous-runs-api"},
                status=weather.Status,range_start_utc=R2Csv.T(weather.Start),range_end_utc=R2Csv.T(weather.End),
                expected_hours=weather.ExpectedHours,cache_policy="Full complete older chunks: 30 days; recent or partial chunks: 24 hours. No stale fallback. Key includes exact URL/coordinates, model, range and variable set.",
                time_semantics="UTC valid time. Radiation is preceding-hour mean; precipitation/rain preceding-hour sum; temperature, pressure, clouds, humidity and wind instantaneous except provider-defined gusts. See provider docs. Weather end fields join on hour_end_utc.",
                previous_runs_semantics="Suffix _previous_dayN denotes provider fixed lead, 24*N hours before valid time, not proof of publication time or single-run coherent trajectory. Historical forecast stitched series is not ex-ante fixed-lead data.",
                sources,batches=weather.Batches
            });
            WriteJson(Path.Combine(temp,"quality_control.json"),new {
                preprocessing_version="research-hourly-observed.v1",
                first_telemetry_utc=R2Csv.T(analysis.First),last_telemetry_utc=R2Csv.T(analysis.Last),
                expected_hour_bins=hours,unparseable_timestamps=analysis.UnparseableTimestamps,
                unknown_metric_rows=analysis.UnknownMetricRows,
                metric_quality=analysis.Quality,
                full_coverage_hours=analysis.Hours.ToDictionary(x=>x.Key,x=>x.Value.Values.Count(v=>v.CoveredSeconds>=3599.999)),
                per_source_non_null_hours=weather.Series.ToDictionary(x=>x.Name,x=>x.Coverage(weather.Start,weather.End)),
                weather_expected_hours=weather.ExpectedHours,weather_status=weather.Status,
                integration="Finite CONFIRMED/PROBABLE samples, correct units, physically valid except signed battery; duplicate conflicts invalidated. Links 270–330 seconds only, split UTC hour boundaries, trapezoid. No interpolation across gaps, no zero filling. Empty value if no support; partial energy is observed portion only. SOC time-weighted mean, not kWh. No assumption about battery power sign beyond preserving it.",
                geometry="NOAA fractional-year approximation, geometric elevation (no refraction), midpoint UTC, north-clockwise azimuth. Not local shadow or panel orientation. No GTI derived.",
                caution="Hourly values are descriptive and may include information later than a prediction origin. Build causal features in research; never use partial kWh as complete-hour ground truth."
            });
            File.WriteAllText(Path.Combine(temp,"README_R2.txt"),"""
                Solar of Things Research Exporter R2 — PRIVATE RESEARCH PACKAGE
                The root R1 files are unchanged; no production DB writes.
                This ZIP includes exact owner-supplied WGS84 coordinates and energy telemetry. Share only privately.
                weather_reanalysis.csv: ERA5, historical model/reanalysis, not observed panel irradiance.
                weather_historical_forecast.csv: ECMWF IFS archived stitched series, not fixed-lead forecast.
                weather_previous_runs.csv: ECMWF IFS fixed lead days 1–7; not one coherent issued run.
                Weather tables use UTC valid_time_utc; blanks mean missing, not zero. Units and status are in weather_sources.json.
                analytical_hourly.csv: observed partial or full kWh per UTC hour and coverage seconds/fraction per metric; SOC is time-weighted percent. No gap imputation.
                Weather variables ending in _end_ correspond to valid time at the END of the energy hour; radiation is average over that preceding hour. Other variables may be instantaneous; see provider docs.
                solar_geometry.csv: approximate geometric solar position at midpoint, not a shadow model.
                quality_control.json and quality_gaps.csv: explicit limitations. Previous runs may be incomplete for source/model/range; never silently replace with reanalysis.
                No utility bills, tariff data, raw inverter API responses, credentials or original device identifiers.
                No training, forecast model selection or statistical acceptance is performed by this tool.
                Attribution: Open-Meteo.com, Copernicus ERA5, ECMWF IFS; https://open-meteo.com/en/docs
                """,new UTF8Encoding(false));
            progress?.Report(new ExportProgress(5,94,"Verificando manifiesto y generando ZIP"));
            manifest["energy_export_generated_utc"]=manifest["generated_utc"]?.GetValue<string>();
            manifest["generated_utc"]=R2Csv.T(DateTimeOffset.UtcNow);
            manifest["source_exporter_version"]=manifest["exporter_version"]?.GetValue<string>();
            manifest["exporter_version"]=Version;
            manifest["package_version"]="solar-of-things-research-package.v2";
            manifest["weather_status"]=weather.Status;
            manifest["contains_private_site_coordinates"]=true;
            manifest["files"]=JsonSerializer.SerializeToNode(Directory.GetFiles(temp)
                .Where(p=>Path.GetFileName(p)!="manifest.json")
                .Select(p=>new{Name=Path.GetFileName(p),Sha256=Hash(p),Bytes=new FileInfo(p).Length})
                .OrderBy(x=>x.Name,StringComparer.Ordinal).ToArray(),JsonOptions);
            WriteJson(manifestPath,manifest);
            VerifyManifest(temp,manifest);
            var stem="SolarOfThings-ResearchPackage-R2-"+DateTime.Now.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture);
            var output=Path.Combine(outputFolder,stem+".zip");
            if(File.Exists(output))output=Path.Combine(outputFolder,stem+"-"+Guid.NewGuid().ToString("N")[..8]+".zip");
            partial=Path.Combine(outputFolder,"."+Guid.NewGuid().ToString("N")+".zip.partial");
            ZipFile.CreateFromDirectory(temp,partial,CompressionLevel.Optimal,false);
            using(var zip=ZipFile.OpenRead(partial))
            {
                foreach(var file in manifest["files"]!.AsArray())
                {
                    var name=file!["Name"]!.GetValue<string>();
                    var e=zip.GetEntry(name)??throw new InvalidDataException("ZIP incompleto.");
                    using var stream=e.Open();
                    var digest=Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
                    if(e.Length!=file["Bytes"]!.GetValue<long>()||!digest.Equals(file["Sha256"]!.GetValue<string>(),StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("ZIP no coincide con manifiesto.");
                }
                if(zip.GetEntry("manifest.json") is null)throw new InvalidDataException("ZIP sin manifiesto.");
            }
            File.Move(partial,output);
            partial=null;
            progress?.Report(new ExportProgress(5,100,"Paquete generado · meteorología "+weather.Status));
            return new(output,weather.Status);
        }
        finally
        {
            if(partial is not null)try{File.Delete(partial);}catch(IOException){}catch(UnauthorizedAccessException){}
            Clean(temp);
        }
    }

    internal static TimeZoneInfo ResolveTimeZone(string id)
    {
        try{return TimeZoneInfo.FindSystemTimeZoneById(id);}
        catch(TimeZoneNotFoundException)
        {
            if(TimeZoneInfo.TryConvertIanaIdToWindowsId(id,out var windowsId)&&windowsId is not null)
                return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
            throw;
        }
    }
    internal static void VerifyManifest(string root,JsonObject manifest)
    {
        var items=manifest["files"]?.AsArray()??throw new InvalidDataException("Manifiesto sin archivos.");
        if(items.Count==0)throw new InvalidDataException("Manifiesto vacío.");
        var names=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in items)
        {
            var name=item?["Name"]?.GetValue<string>()??throw new InvalidDataException("Archivo sin nombre.");
            if(name!=Path.GetFileName(name)||name=="manifest.json"||!names.Add(name))
                throw new InvalidDataException("Nombre de archivo de manifiesto inválido.");
            var p=Path.Combine(root,name);
            if(!File.Exists(p)||new FileInfo(p).Length!=item!["Bytes"]!.GetValue<long>()||
                !Hash(p).Equals(item["Sha256"]!.GetValue<string>(),StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Hash o tamaño de archivo no coincide: "+name);
        }
        if(!names.Contains("normalized_metrics.csv"))throw new InvalidDataException("Manifiesto sin telemetría.");
    }
    internal static string Hash(string p)
    {
        using var stream=File.OpenRead(p);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }
    internal static void WriteJson<T>(string path,T value)=>File.WriteAllText(path,JsonSerializer.Serialize(value,JsonOptions),new UTF8Encoding(false));
    private static void Clean(string p){try{if(Directory.Exists(p))Directory.Delete(p,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
}
