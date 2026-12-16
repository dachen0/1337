using Sim;
using Sim.State;

namespace Game;

/// <summary>
/// Thins the army counters where small realms crowd the map (the earth's Holy Roman Empire and Italy hold hundreds):
/// a realm's markers are drawn only when its land covers at least <see cref="MinScreenArea"/> screen pixels at the
/// current zoom, so they come back one realm after another as the map is zoomed in. The player's own, the selected
/// country's and the selected army's, and those of the player's enemies, always show.
/// Land areas are sums of the provinces' pixel areas, worked out again only when ownership changes; the test per
/// army is a multiply and a compare.
/// </summary>
public sealed class MarkerThinning
{
    /// <summary>
    /// Screen pixels a realm's land must cover for its markers to show: a 50-pixel square, a little more than two army
    /// counters (54×20). Much below it the counters of neighbouring small realms overlap into a heap.
    /// </summary>
    public const float MinScreenArea = 2500;

    double[] area = Array.Empty<double>();
    Simulation? seenSim;
    int seenOwnership = -1;

    float minMapArea; // MinScreenArea in map pixels at this frame's zoom
    int player = -1, selectedCountry = -1, selectedArmy = -1;
    Simulation sim = null!;

    /// <summary>Call once per frame before <see cref="Shows"/>.</summary>
    public void Begin(Simulation s, float zoom, int playerCountry, int selectedProvince, int selectedArmyId)
    {
        sim = s;
        if (!ReferenceEquals(s, seenSim) || s.OwnershipVersion != seenOwnership)
        {
            seenSim = s;
            seenOwnership = s.OwnershipVersion;
            var map = s.Map;
            var provinces = s.State.Provinces;
            if (area.Length != s.State.Countries.Count) area = new double[s.State.Countries.Count];
            else Array.Clear(area);
            for (int p = 0; p < provinces.Length; p++)
            {
                int o = provinces[p].Owner;
                if ((uint)o < (uint)area.Length) area[o] += map.Provinces[p].Area;
            }
        }
        minMapArea = MinScreenArea / Math.Max(1e-4f, zoom * zoom);
        player = playerCountry;
        selectedArmy = selectedArmyId;
        selectedCountry = selectedProvince >= 0 ? s.State.Provinces[selectedProvince].Owner
            : selectedArmyId >= 0 ? s.FindArmy(selectedArmyId)?.Owner ?? -1
            : -1;
    }

    /// <summary>True when the realm is large enough on screen for its markers.</summary>
    public bool Large(int country) => (uint)country >= (uint)area.Length || area[country] >= minMapArea;

    /// <summary>Whether to draw this army's counter.</summary>
    public bool Shows(Army a) =>
        Large(a.Owner) || a.Owner == player || a.Owner == selectedCountry || a.Id == selectedArmy
        || (player >= 0 && sim.AtWar(player, a.Owner));
}
