using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace SolarOfThings.ResearchExporter;

internal sealed record AddressCandidate(string Label,double Latitude,double Longitude,string Precision)
{
    public string Display => Label+"  ["+Precision+"]";
}

internal static class R2Geocoder
{
    internal static async Task<IReadOnlyList<AddressCandidate>> SearchAsync(string address,HttpClient http)
    {
        if(string.IsNullOrWhiteSpace(address))throw new ArgumentException("Introduce calle, número, comuna y país.");
        using var response=await http.GetAsync("https://photon.komoot.io/api/?q="+Uri.EscapeDataString(address.Trim())+"&limit=6&lang=es").ConfigureAwait(false);
        if(!response.IsSuccessStatusCode)throw new HttpRequestException("Geocodificador HTTP "+(int)response.StatusCode);
        return Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
    }
    internal static IReadOnlyList<AddressCandidate> Parse(string json)
    {
        using var doc=JsonDocument.Parse(json);
        if(!doc.RootElement.TryGetProperty("features",out var features)||features.ValueKind!=JsonValueKind.Array)
            throw new InvalidDataException("Respuesta geográfica inválida.");
        var results=new List<AddressCandidate>();
        foreach(var f in features.EnumerateArray())
        {
            if(!f.TryGetProperty("geometry",out var g)||!g.TryGetProperty("coordinates",out var coords)||coords.ValueKind!=JsonValueKind.Array||coords.GetArrayLength()<2)continue;
            if(coords[0].ValueKind!=JsonValueKind.Number||coords[1].ValueKind!=JsonValueKind.Number||!coords[0].TryGetDouble(out var lon)||!coords[1].TryGetDouble(out var lat))continue;
            if(!double.IsFinite(lat)||!double.IsFinite(lon)||Math.Abs(lat)>90||Math.Abs(lon)>180)continue;
            if(!f.TryGetProperty("properties",out var p)||p.ValueKind!=JsonValueKind.Object)continue;
            string S(string key)=>p.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
            var street=S("street");var number=S("housenumber");var type=S("type");
            // Do not offer city, district or street centroids as a site location.
            if(string.IsNullOrWhiteSpace(street)||string.IsNullOrWhiteSpace(number))continue;
            var label=string.Join(", ",new[]{street+" "+number,S("district"),S("city"),S("state"),S("country")}.Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct());
            var candidate=new AddressCandidate(label,lat,lon,"Dirección numerada; precisión física no verificada");
            if(!results.Any(x=>x.Latitude==lat&&x.Longitude==lon))results.Add(candidate);
        }
        return results;
    }
}
