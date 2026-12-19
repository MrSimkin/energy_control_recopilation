using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace SolarOfThings.ResearchExporter;

internal static class R2SelfTest
{
    private static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException("SELF_TEST: "+message);
    }
    internal static async Task RunAsync(string reportPath)
    {
        var temp=Path.Combine(Path.GetTempPath(),"SolarResearchR2Test",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        var lines=new List<string>();
        try
        {
            var site=new SiteLocation(0.123456789,-0.987654321,30,180,"synthetic");
            site.Validate();
            var settings=new R2Settings("synthetic.db",temp,true,site);
            settings.Save(temp);
            var loaded=R2Settings.Load(temp,out var failed);
            Check(!failed&&loaded==settings,"settings round trip exact");
            Check(R2Settings.ParseNumber("-33,123456","test")==-33.123456,"decimal comma");
            Check(R2Settings.ParseNumber("-33.123456","test")==-33.123456,"decimal point");
            try{new SiteLocation(91,0).Validate();throw new InvalidOperationException("invalid coordinate accepted");}
            catch(ArgumentException){}
            Check(R2Weather.CacheKey(R2Weather.RequestUri(R2Weather.Sources[0],site,new(2024,3,1),new(2024,3,20)))!=
                R2Weather.CacheKey(R2Weather.RequestUri(R2Weather.Sources[0],site with{Latitude=site.Latitude+.000001},new(2024,3,1),new(2024,3,20))),"cache site isolation");
            var geocoded=R2Geocoder.Parse("""
                {"features":[{"geometry":{"coordinates":[-70.123456,-33.123456]},"properties":{"street":"Fixture","housenumber":"123","city":"Fixture City","country":"Chile"}},{"geometry":{"coordinates":[-70,-33]},"properties":{"type":"city","city":"Fixture City"}}]}
                """);
            Check(geocoded.Count==1&&geocoded[0].Latitude==-33.123456&&geocoded[0].Longitude==-70.123456,"address geocoder coordinates order and centroid rejection");
            var addressSettings=settings with { AddressQuery="Fixture 123, Fixture City, Chile", Site=site with { CoordinateSource="photon_openstreetmap_address",CoordinatePrecision="address_level_unverified_panel" } };
            addressSettings.Save(temp);
            Check(R2Settings.Load(temp,out failed)==addressSettings&&!failed,"address provenance persists");
            lines.Add("PASS: exact coordinates, settings, locale and cache isolation");
            lines.Add("PASS: geocoder address candidate, lat/lon order, centroid rejection and persistence");

            var start=new DateTimeOffset(2024,3,20,10,58,0,TimeSpan.Zero);
            var bins=new Dictionary<DateTimeOffset,HourValue>();
            R2Analysis.AddLink(bins,new(start,1000,true),new(start.AddMinutes(5),1000,true));
            Check(bins.Count==2,"split at hour");
            Check(Math.Abs(bins[R2Csv.FloorHour(start)].CoveredSeconds-120)<1e-6,"first coverage");
            Check(Math.Abs(bins[R2Csv.FloorHour(start.AddHours(1))].CoveredSeconds-180)<1e-6,"second coverage");
            Check(Math.Abs(bins.Values.Sum(x=>x.Value(false)??0)-1.0/12)<1e-10,"energy conservation");
            Check(new HourValue().Value(false)==null,"missing not zero");
            var zero=new HourValue();zero.Add(0,0,300,true);Check(zero.Value(false)==0,"observed zero");
            var solar=R2Analysis.Solar(new DateTimeOffset(2024,3,20,12,0,0,TimeSpan.Zero),new(0,0));
            Check(solar.Elevation>85&&solar.Elevation<=90,"equinox geometry");
            var tz=R2PackageExporter.ResolveTimeZone("America/Santiago");
            Check(TimeZoneInfo.ConvertTime(new DateTimeOffset(2024,1,15,12,0,0,TimeSpan.Zero),tz).Offset!=
                TimeZoneInfo.ConvertTime(new DateTimeOffset(2024,7,15,12,0,0,TimeSpan.Zero),tz).Offset,"DST preserved");
            lines.Add("PASS: UTC split, integration, observed zero, missing, solar position and DST");

            var db=Path.Combine(temp,"synthetic.db");
            using(var connection=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=db,Pooling=false}.ToString()))
            {
                connection.Open();
                using var cmd=connection.CreateCommand();
                cmd.CommandText="""
                    CREATE TABLE schema_migration(version INTEGER);
                    INSERT INTO schema_migration VALUES(17);
                    CREATE TABLE normalized_metric_sample(device_id TEXT,recorded_at_utc TEXT,metric_key TEXT,normalized_value REAL,normalized_unit TEXT,confidence TEXT,quality TEXT,source_attribute_key TEXT,normalization_rule_version TEXT);
                    INSERT INTO normalized_metric_sample VALUES('fixture-original-id','2024-03-20T10:00:00Z','grid_import_power_w',1000,'W','CONFIRMED','OK','fixture','v1');
                    INSERT INTO normalized_metric_sample VALUES('fixture-original-id','2024-03-20T10:05:00Z','grid_import_power_w',1000,'W','CONFIRMED','OK','fixture','v1');
                    CREATE TABLE history_day_status(device_id TEXT,local_date TEXT,timezone TEXT,source TEXT,status TEXT,frame_count INTEGER,page_count INTEGER,first_at_utc TEXT,last_at_utc TEXT,retry_count INTEGER);
                    CREATE TABLE history_sample(device_id TEXT,recorded_at_utc TEXT,attribute_key TEXT,value_json TEXT,is_missing INTEGER);
                    CREATE TABLE raw_api_capture(device_id TEXT,response_json TEXT,retrieved_utc TEXT,operation TEXT);
                    CREATE TABLE app_setting(key TEXT,value TEXT);
                    """;
                cmd.ExecuteNonQuery();
            }
            var dbBefore=R2PackageExporter.Hash(db);
            var classic=await R2PackageExporter.ExportAsync(new R2Settings(db,Path.Combine(temp,"classic"),false,null),null);
            SqliteConnection.ClearAllPools();
            Check(classic.WeatherStatus=="NOT_REQUESTED"&&dbBefore==R2PackageExporter.Hash(db),"legacy export does not modify DB");
            using(var archive=ZipFile.OpenRead(classic.ZipPath))
            {
                using var mr=new StreamReader(archive.GetEntry("manifest.json")!.Open());
                Check(JsonNode.Parse(mr.ReadToEnd())!["package_version"]!.GetValue<string>()=="solar-of-things-research-package.v1","classic R1 contract");
                using var cr=new StreamReader(archive.GetEntry("normalized_metrics.csv")!.Open());
                Check(!cr.ReadToEnd().Contains("fixture-original-id"),"original device ID excluded");
            }
            lines.Add("PASS: R1 SQLite read-only extraction, pseudonymization and DB hash unchanged");

            var fixture=Path.Combine(temp,"legacy");Directory.CreateDirectory(fixture);
            var csv=Path.Combine(fixture,"normalized_metrics.csv");
            using(var w=R2Csv.Writer(csv))
            {
                R2Csv.Row(w,["research_device","recorded_at_utc","metric_key","normalized_value","normalized_unit","confidence","quality","source_attribute_key","normalization_rule_version"]);
                foreach(var key in R2Analysis.Metrics)
                {
                    var soc=key=="battery_soc_pct";var val=soc?"50":key=="battery_power_w"?"-100":"1000";
                    var unit=soc?"%":"W";
                    foreach(var t in new[]{start,start.AddMinutes(5),start.AddMinutes(15),start.AddMinutes(20)})
                        R2Csv.Row(w,["research-device-1",R2Csv.T(t),key,val,unit,"CONFIRMED","OK","synthetic","fixture"]);
                    // Identical duplicate vs conflicting timestamp: invalidate the latter.
                    R2Csv.Row(w,["research-device-1",R2Csv.T(start),key,val,unit,"CONFIRMED","OK","synthetic","fixture"]);
                    R2Csv.Row(w,["research-device-1",R2Csv.T(start.AddMinutes(20)),key,soc?"51":"500",unit,"CONFIRMED","OK","synthetic","fixture"]);
                }
            }
            foreach(var name in new[]{"mode_context.csv","historical_soc_config.csv","history_day_status.csv","research_settings.json","README.txt"})
                File.WriteAllText(Path.Combine(fixture,name),"synthetic fixture\n");
            var a=R2Analysis.Read(csv,Path.Combine(temp,"fixture_gaps.csv"));
            foreach(var key in R2Analysis.Metrics)
            {
                Check(a.Quality[key].AcceptedLinks==1&&a.Quality[key].IrregularLinks==1&&a.Quality[key].InvalidEndpointLinks==1,"gap detection "+key);
                Check(a.Quality[key].DuplicateRows==2&&a.Quality[key].ConflictingTimestamps==1,"duplicate handling "+key);
                Check(Math.Abs(a.Quality[key].CoveredSeconds-300)<1e-6,"covered seconds "+key);
            }
            Check(a.Hours["battery_power_w"].Values.Sum(x=>x.Value(false)??0)<0,"signed battery");
            Check(a.Hours["battery_soc_pct"].Values.All(x=>Math.Abs(x.Value(true)!.Value-50)<1e-6),"SOC not energy");
            var original=Directory.GetFiles(fixture).ToDictionary(p=>Path.GetFileName(p),R2PackageExporter.Hash);
            R2PackageExporter.WriteJson(Path.Combine(fixture,"manifest.json"),new{
                package_version="solar-of-things-research-package.v1",exporter_version="research-exporter.v1",
                generated_utc="2024-03-20T00:00:00Z",timezone="America/Santiago",row_counts=new{normalized_metrics=30},
                files=Directory.GetFiles(fixture).Select(p=>new{Name=Path.GetFileName(p),Sha256=R2PackageExporter.Hash(p),Bytes=new FileInfo(p).Length}).ToArray()
            });
            var zip=Path.Combine(temp,"legacy.zip");ZipFile.CreateFromDirectory(fixture,zip);
            var output=Path.Combine(temp,"out");var cache=Path.Combine(temp,"cache");
            var handler=new FixtureWeatherHandler();
            using var http=new HttpClient(handler);
            var result=await R2PackageExporter.EnrichAsync(zip,output,site,cache,http,null);
            Check(result.WeatherStatus=="COMPLETE"&&handler.Calls==3,"weather fixture sources");
            var extracted=Path.Combine(temp,"expanded");ZipFile.ExtractToDirectory(result.ZipPath,extracted);
            var m=JsonNode.Parse(File.ReadAllText(Path.Combine(extracted,"manifest.json")))!.AsObject();
            R2PackageExporter.VerifyManifest(extracted,m);
            Check(m["package_version"]!.GetValue<string>()=="solar-of-things-research-package.v2","R2 manifest version");
            foreach(var (file,hash) in original)Check(R2PackageExporter.Hash(Path.Combine(extracted,file))==hash,"R1 preserved "+file);
            using(var reader=new Microsoft.VisualBasic.FileIO.TextFieldParser(Path.Combine(extracted,"analytical_hourly.csv")))
            {
                reader.SetDelimiters(",");
                var header=reader.ReadFields()!;
                var row=reader.ReadFields()!;
                var i=Array.IndexOf(header,"reanalysis_end_shortwave_radiation");
                var expected=R2Csv.F(new DateTimeOffset(2024,3,20,11,0,0,TimeSpan.Zero).ToUnixTimeSeconds()/3600%24);
                Check(i>=0&&row[i]==expected,"radiation joined to hour END");
            }
            var r2=await R2PackageExporter.EnrichAsync(zip,output,site,cache,http,null);
            Check(handler.Calls==3&&r2.WeatherStatus=="COMPLETE"&&result.ZipPath!=r2.ZipPath,"cache reuse, unique package");
            lines.Add("PASS: fixture package, all R1 payload hashes, manifest, three sources, end-hour radiation, cache reuse");

            using var unavailable=new HttpClient(new FixtureWeatherHandler(true));
            var r3=await R2PackageExporter.EnrichAsync(zip,output,site,Path.Combine(temp,"empty-cache"),unavailable,null);
            Check(r3.WeatherStatus=="UNAVAILABLE"&&File.Exists(r3.ZipPath),"HTTP failure still returns energy package");
            var one=new WeatherSource("fixture","https://example.invalid","fixture",["temperature_2m"],0);
            var payload=JsonSerializer.Serialize(new{utc_offset_seconds=0,hourly_units=new{temperature_2m="°C"},
                hourly=new{time=new[]{new DateTimeOffset(2024,3,20,0,0,0,TimeSpan.Zero).ToUnixTimeSeconds()},temperature_2m=new double?[]{null}}});
            var parsed=R2Weather.Parse(payload,one,new(2024,3,20),new(2024,3,20));
            Check(parsed.Counts["temperature_2m"]==0&&parsed.Values.Values.Single()[0]==null,"null weather preserved");
            lines.Add("PASS: provider failure, missing meteorology, partial status and package retained");
            lines.Add("SELF_TEST_PASS");
            File.WriteAllLines(reportPath,lines);
        }
        catch(Exception ex)
        {
            lines.Add("SELF_TEST_FAIL: "+ex);
            File.WriteAllLines(reportPath,lines);
            throw;
        }
        finally{try{Directory.Delete(temp,true);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }

    private sealed class FixtureWeatherHandler(bool fail=false):HttpMessageHandler
    {
        public int Calls{get;private set;}
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Calls++;
            if(fail)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            var query=request.RequestUri!.Query.TrimStart('?').Split('&').Select(s=>s.Split('=',2))
                .ToDictionary(a=>Uri.UnescapeDataString(a[0]),a=>Uri.UnescapeDataString(a[1]));
            var first=DateOnly.ParseExact(query["start_date"],"yyyy-MM-dd",CultureInfo.InvariantCulture);
            var last=DateOnly.ParseExact(query["end_date"],"yyyy-MM-dd",CultureInfo.InvariantCulture);
            var t0=new DateTimeOffset(first.ToDateTime(TimeOnly.MinValue,DateTimeKind.Utc)).ToUnixTimeSeconds();
            var times=Enumerable.Range(0,(last.DayNumber-first.DayNumber+1)*24).Select(h=>t0+h*3600L).ToArray();
            var vars=query["hourly"].Split(',');
            var hourly=new Dictionary<string,object>{["time"]=times};
            foreach(var v in vars)hourly[v]=times.Select(t=>(double)(t/3600%24)).ToArray();
            var obj=new{utc_offset_seconds=0,latitude=0.1,longitude=-1.0,elevation=10,
                hourly_units=vars.ToDictionary(v=>v,v=>v.Contains("radiation")||v.Contains("irradiance")?"W/m²":"fixture-unit"),hourly};
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {Content=new StringContent(JsonSerializer.Serialize(obj),Encoding.UTF8,"application/json")});
        }
    }
}
