using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// Seasons by place (Geography.SeasonAt, SeasonShiftMonths) on the generated world, whose rows run from
/// campaign_lat_top to campaign_lat_bottom (70 to -70): with geo_season_by_place off, as on every world but the globe,
/// nothing there is southern and the season is the calendar month, so a system that reads the accessor in place of the
/// calendar keeps the generated world's pinned hashes. (The accessor once turned the rows below the middle of the
/// generated map six months on, and Disease.Season moved the pinned hashes when it read it.)
/// </summary>
public class SeasonByPlaceTests : IClassFixture<WorldFixture>
{
    readonly WorldFixture w;
    public SeasonByPlaceTests(WorldFixture w) { this.w = w; }

    [Fact]
    public void WithTheDefineOffTheSeasonIsTheCalendarEverywhere()
    {
        Assert.False(w.Data.Defines.GeoSeasonByPlace);
        Assert.True(w.Data.Defines.CampaignLatBottom < 0); // the generated map has rows "south of the equator"
        var sim = Simulation.NewGame(w.Data, 1);
        int start = sim.State.Day;
        for (int p = 0; p < w.Data.Map.Count; p++)
        {
            Assert.Equal(0, sim.SeasonShiftMonths(p));
            for (int d = 0; d < 365; d += 29)
            {
                var s = sim.SeasonAt(p, start + d);
                Assert.Equal(new Date(start + d).Month, s.Month);
                Assert.False(s.South);
                Assert.Equal(0, s.ShiftMonths);
            }
        }
    }

    [Fact]
    public void WithTheDefineOnTheGeneratedWorldsSouthernRowsTurn()
    {
        // The same world with the define on: its southern rows are read as south, which is why the define gates it.
        var on = GameData.Load(WorldFixture.WithDefines(w.Source, "{ \"geo_season_by_place\": true }"));
        var sim = Simulation.NewGame(on, 1);
        int south = Enumerable.Range(0, on.Map.Count).Count(p => !on.Map.Provinces[p].Sea && sim.SeasonShiftMonths(p) == 6);
        Assert.True(south > 0);
        int p0 = Enumerable.Range(0, on.Map.Count).First(p => !on.Map.Provinces[p].Sea && sim.SeasonShiftMonths(p) == 6);
        Assert.Equal(7, sim.SeasonAt(p0, sim.State.Day).Month); // 1 January is July's season there
    }

    [Fact]
    public void ThePlaneIsTheLabelPixelOnRegionalMaps()
    {
        var map = w.Data.Map;
        for (int p = 0; p < map.Count; p += 7)
        {
            var (x, y) = map.PlaneXY(p, 1.6);
            Assert.Equal((double)map.Provinces[p].CenterX, x);
            Assert.Equal((double)map.Provinces[p].CenterY, y);
        }
    }
}
