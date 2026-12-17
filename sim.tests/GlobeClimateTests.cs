using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sim.Tests;

/// <summary>
/// The globe's climate classes against stations of known Köppen class (worlds/globe/README.md, "Climate on the whole
/// Earth"): the generated map/geography.json, read at the land province whose label point is nearest each station.
/// Before 18 December north China was "mediterranean", the Congo "steppe" and south China's rice lands dry.
/// </summary>
public class GlobeClimateTests
{
    static (List<(double Lat, double Lon, string Id)> Land, JsonElement Geo)? data;
    static readonly object Gate = new();

    static JsonDocument Parse(string path) =>
        JsonDocument.Parse(Regex.Replace(File.ReadAllText(path), @"^\s*//.*$", "", RegexOptions.Multiline));

    static (List<(double Lat, double Lon, string Id)> Land, JsonElement Geo) Load()
    {
        lock (Gate)
        {
            if (data != null) return data.Value;
            var map = Path.Combine(WorldFixture.FindRoot(), "worlds", "globe", "map");
            var land = new List<(double, double, string)>();
            foreach (var e in Parse(Path.Combine(map, "earth_provinces.json")).RootElement.EnumerateArray())
                if (!e.GetProperty("sea").GetBoolean() && !(e.TryGetProperty("lake", out var l) && l.GetBoolean()))
                    land.Add((e.GetProperty("lat").GetDouble(), e.GetProperty("lon").GetDouble(), e.GetProperty("id").GetInt32().ToString()));
            var geo = Parse(Path.Combine(map, "geography.json")).RootElement.GetProperty("provinces").Clone();
            data = (land, geo);
            return data.Value;
        }
    }

    static JsonElement At(double lat, double lon)
    {
        var (land, geo) = Load();
        static double D(double a, double b, double c, double d)
        {
            double p1 = a * Math.PI / 180, p2 = c * Math.PI / 180, dl = (d - b) * Math.PI / 180;
            return Math.Acos(Math.Clamp(Math.Sin(p1) * Math.Sin(p2) + Math.Cos(p1) * Math.Cos(p2) * Math.Cos(dl), -1, 1));
        }
        var best = land.MinBy(x => D(lat, lon, x.Lat, x.Lon));
        return geo.GetProperty(best.Id);
    }

    [Theory]
    // Beijing's January (-3.1 to -3.7 °C in the WMO normals) sits on Köppen's -3 °C line: Dwa or Cwa, never Cs.
    [InlineData("Beijing", 39.9, 116.4, "continental|steppe|subtropical")]
    [InlineData("Wuhan", 30.6, 114.3, "subtropical")]
    [InlineData("Harbin", 45.8, 126.6, "continental")]
    [InlineData("Kisangani", 0.5, 25.2, "tropical")]
    [InlineData("Manaus", -3.1, -60.0, "tropical")]
    [InlineData("Lusaka", -15.4, 28.3, "subtropical")]
    [InlineData("Cape Town", -33.9, 18.4, "mediterranean")]
    [InlineData("Perth", -31.95, 115.86, "mediterranean")]
    [InlineData("San Francisco", 37.8, -122.4, "mediterranean")]
    [InlineData("Santiago", -33.4, -70.7, "mediterranean")]
    [InlineData("Chicago", 41.9, -87.6, "continental")]
    [InlineData("Rome", 41.9, 12.5, "mediterranean")]
    [InlineData("Cairo", 30.0, 31.2, "desert")]
    [InlineData("Moscow", 55.75, 37.6, "continental")]
    public void TheClimateClassIsKoppens(string station, double lat, double lon, string want)
    {
        string got = At(lat, lon).GetProperty("climate").GetString()!;
        Assert.True(want.Split('|').Contains(got), $"{station}: {got}, want {want}");
    }

    [Fact]
    public void TheMonsoonLandsAreWetEnoughForRice()
    {
        // Guangzhou 1,700 mm, Wuhan 1,270, Tokyo 1,530 (WMO normals): wet rice wants 1,000 on a river or 1,200.
        foreach (var (lat, lon) in new[] { (23.1, 113.3), (30.6, 114.3), (35.7, 139.7) })
        {
            var g = At(lat, lon);
            Assert.InRange(g.GetProperty("rain").GetDouble(), 1000, 3000);
            Assert.True(g.GetProperty("summer_rain").GetDouble() >= 0.65);
        }
    }
}
