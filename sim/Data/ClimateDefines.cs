namespace Sim.Data;

/// <summary>
/// Climate over time (sim/Systems/Climate.cs; docs/design/climate_change.md). Values and their sources:
/// data/common/defines/04_climate.json and docs/research/climate_change.md. Temperatures are anomalies in °C against
/// the province's normals (map/geography.json), moisture in standard deviations of the growing season's rain.
/// </summary>
public sealed partial class Defines
{
    /// <summary>Climate that changes over time. Off: every year's weather is the harvest's own draw, exactly as before.</summary>
    public bool ClimateEnabled = false;

    // --- Where the anomalies live: a grid of nodes, regular in km east-west and in degrees of latitude ---
    public double ClimateNodeKm = 1000;
    public double ClimateNodeLat = 7;

    // --- Temperature of the growing season, °C at a place of 50° latitude ---
    /// <summary>Century-scale wander of the whole world: AR(1) with this stationary SD and year-to-year persistence.</summary>
    public double ClimateSlowSd = 0.15;
    public double ClimateSlowPersistence = 0.98;
    /// <summary>Decades: a regional AR(1) (cold decades of 1,000–3,000 km).</summary>
    public double ClimateDecadeSd = 0.30;
    public double ClimateDecadePersistence = 0.75;
    /// <summary>Fresh each year: the summer's own regional anomaly.</summary>
    public double ClimateSummerSd = 0.55;
    /// <summary>Correlation lengths of temperature anomalies: km east-west and degrees north-south.</summary>
    public double ClimateTempKm = 1800;
    public double ClimateTempLat = 14;
    /// <summary>Amplitude of temperature anomalies in the tropics against 50°; it grows towards the poles up to the maximum.</summary>
    public double ClimateTropicsAmplitude = 0.5;
    public double ClimatePolarAmplitude = 1.2;

    // --- Winter, °C at 50° ---
    public double ClimateWinterSd = 1.2;
    /// <summary>Share of the decadal anomaly that winters follow.</summary>
    public double ClimateWinterDecade = 0.8;

    // --- Moisture of the growing season, in SDs of its rain ---
    /// <summary>Correlation lengths of moisture: km east-west and degrees north-south (zonal bands, as storm tracks).</summary>
    public double ClimateWetKm = 1500;
    public double ClimateWetLat = 8;
    /// <summary>0: no seesaw. 1: the moisture and winter patterns sum to zero over a few thousand km, so wet faces dry and mild faces harsh.</summary>
    public double ClimateSeesaw = 0.8;
    /// <summary>Share of moisture variance in a pattern that persists from year to year, and its persistence.</summary>
    public double ClimateWetPersistentShare = 0.4;
    public double ClimateWetPersistence = 0.5;
    /// <summary>Correlation between a summer's fresh wetness and its coolness (cloudy summers are cool and wet).</summary>
    public double ClimateWetCold = 0.5;

    // --- The monsoon and the floods it feeds ---
    /// <summary>Persistence of the world's monsoon index (an ENSO-like swing), and its weight in the rain of summer-rain lands.</summary>
    public double ClimateMonsoonPersistence = 0.3;
    public double ClimateMonsoonWeight = 0.7;
    /// <summary>Summer-rain lands: at least this share of rain in the warm half-year (full at + 0.15) and this mean temperature (°C, full at + 5).</summary>
    public double ClimateMonsoonShare = 0.5;
    public double ClimateMonsoonTemp = 15;
    /// <summary>Share of the drought sensitivity (climate_yield_dry) that summer-rain lands have where their rain is ample.</summary>
    public double ClimateMonsoonDry = 0.5;
    /// <summary>A flood fails when its source's moisture is this many SDs below normal.</summary>
    public double ClimateFloodFail = -0.75;

    // --- Eruptions: random arrivals, heavy-tailed sizes (Tg of sulphur in the stratosphere) ---
    public double ClimateEruptionsPerCentury = 7;
    public double ClimateEruptionMinTg = 5;
    /// <summary>Pareto tail of sizes: P(size > x) = (min / x)^tail.</summary>
    public double ClimateEruptionTail = 1.7;
    public double ClimateEruptionMaxTg = 80;
    /// <summary>Summer cooling at 50–60° (°C) per Tg^(2/3), in the first summer; then each later year's share.</summary>
    public double ClimateEruptionCooling = 0.112;
    public double[] ClimateEruptionDecay = { 1.0, 0.6, 0.25 };
    /// <summary>Cooling in the tropics against 50–60°.</summary>
    public double ClimateEruptionTropics = 0.4;
    /// <summary>Share of eruptions near the equator (both hemispheres); the rest cool one hemisphere (the other this much).</summary>
    public double ClimateEruptionTropicalShare = 0.7;
    public double ClimateEruptionOtherHemisphere = 0.2;
    /// <summary>Winter cooling against summer cooling.</summary>
    public double ClimateEruptionWinter = 0.3;
    /// <summary>Weaker monsoon, in SDs of the monsoon index per Tg^(2/3) (decaying as the cooling).</summary>
    public double ClimateEruptionMonsoon = 0.2;

    // --- Harvests: yield change per °C and per SD of moisture ---
    /// <summary>Yield per °C where the growing season is short (cold-limited), and in mild lands where the summer is not hot.</summary>
    public double ClimateYieldCold = 0.15;
    public double ClimateYieldMild = 0.04;
    /// <summary>Cold-limited: full below climate_season_margin days above 5 °C, none from climate_season_full.</summary>
    public double ClimateSeasonMargin = 140;
    public double ClimateSeasonFull = 260;
    /// <summary>The mild-land term fades as the warmest month goes from climate_summer_warm to climate_summer_hot (°C).</summary>
    public double ClimateSummerWarm = 22;
    public double ClimateSummerHot = 28;
    /// <summary>Yield per SD of moisture where rain limits the crop (drought hurts), and where cool summers are wet (rain spoils).</summary>
    public double ClimateYieldDry = 0.10;
    public double ClimateYieldWet = 0.06;
    /// <summary>Rain is ample at climate_rain_ample + climate_rain_per_c × (mean − 5 °C) mm, scant at climate_rain_scant of that.</summary>
    public double ClimateRainAmple = 500;
    public double ClimateRainPerC = 30;
    public double ClimateRainScant = 0.4;
    /// <summary>Wet harm fades as the warmest month goes from climate_wet_cool to climate_wet_cool + 8 °C.</summary>
    public double ClimateWetCool = 16;
    /// <summary>Yield of an irrigated valley per SD of its flood.</summary>
    public double ClimateYieldFlood = 0.15;
    /// <summary>Share of the climate's variance taken back out of the local weather (1: a province swings as much as before).</summary>
    public double ClimateWeatherRescale = 1.0;
    /// <summary>The local weather keeps at least this share of its variance.</summary>
    public double ClimateWeatherMinShare = 0.4;

    // --- What is recorded ---
    /// <summary>A region's harvest failed when its mean yield was this share of normal or less (runs of failed harvests).</summary>
    public double ClimateFailedYield = 0.8;
    /// <summary>Winters this much colder than normal (°C, at 50°) over a region are great frosts.</summary>
    public double ClimateFrost = -3.0;
    /// <summary>Eruptions cooling 50° by at least this (°C) are recorded as a dust veil; Major from the second value.</summary>
    public double ClimateVeilNotable = 0.5;
    public double ClimateVeilMajor = 0.8;
}

/// <summary>Checks of the climate defines (called from GameData.Validate).</summary>
public static class ClimateDefinesCheck
{
    public static void Validate(Defines d, List<string> errors)
    {
        void Need(bool ok, string what) { if (!ok) errors.Add("common/defines: " + what); }
        static bool Share(double v) => v >= 0 && v <= 1;
        static bool Persist(double v) => v >= 0 && v < 1;
        static bool Pos(double v) => v > 0 && double.IsFinite(v);
        static bool NonNeg(double v) => v >= 0 && double.IsFinite(v);
        Need(Pos(d.ClimateNodeKm) && Pos(d.ClimateNodeLat), "climate_node_km and climate_node_lat must be above zero");
        Need(Pos(d.ClimateTempKm) && Pos(d.ClimateTempLat) && Pos(d.ClimateWetKm) && Pos(d.ClimateWetLat), "climate correlation lengths must be above zero");
        Need(NonNeg(d.ClimateSlowSd) && NonNeg(d.ClimateDecadeSd) && NonNeg(d.ClimateSummerSd) && NonNeg(d.ClimateWinterSd), "climate SDs must be zero or more");
        Need(Persist(d.ClimateSlowPersistence) && Persist(d.ClimateDecadePersistence) && Persist(d.ClimateWetPersistence) && Persist(d.ClimateMonsoonPersistence),
            "climate persistences must be from 0 to below 1");
        Need(Share(d.ClimateSeesaw) && Share(d.ClimateWetPersistentShare) && Share(d.ClimateWetCold) && Share(d.ClimateMonsoonWeight)
             && Share(d.ClimateEruptionTropicalShare) && Share(d.ClimateWeatherRescale) && Share(d.ClimateWeatherMinShare) && Share(d.ClimateWinterDecade) && Share(d.ClimateMonsoonDry),
            "climate shares (seesaw, wet persistent share, wet cold, monsoon weight, tropical share, weather rescale and min share, winter decade) must be 0 to 1 (also climate_monsoon_dry)");
        Need(NonNeg(d.ClimateTropicsAmplitude) && d.ClimatePolarAmplitude >= 1 && double.IsFinite(d.ClimatePolarAmplitude), "need climate_tropics_amplitude >= 0 and climate_polar_amplitude >= 1");
        Need(NonNeg(d.ClimateEruptionsPerCentury) && d.ClimateEruptionsPerCentury <= 100, "climate_eruptions_per_century must be 0 to 100");
        Need(Pos(d.ClimateEruptionMinTg) && d.ClimateEruptionMaxTg >= d.ClimateEruptionMinTg && Pos(d.ClimateEruptionTail), "need 0 < climate_eruption_min_tg <= climate_eruption_max_tg and climate_eruption_tail > 0");
        Need(NonNeg(d.ClimateEruptionCooling) && NonNeg(d.ClimateEruptionTropics) && NonNeg(d.ClimateEruptionWinter) && NonNeg(d.ClimateEruptionMonsoon)
             && NonNeg(d.ClimateEruptionOtherHemisphere), "climate eruption effects must be zero or more");
        Need(d.ClimateEruptionDecay.Length is >= 1 and <= 10 && d.ClimateEruptionDecay.All(NonNeg), "climate_eruption_decay needs 1 to 10 shares, each zero or more");
        Need(NonNeg(d.ClimateYieldCold) && NonNeg(d.ClimateYieldMild) && NonNeg(d.ClimateYieldDry) && NonNeg(d.ClimateYieldWet) && NonNeg(d.ClimateYieldFlood),
            "climate yield sensitivities must be zero or more");
        Need(d.ClimateSeasonFull > d.ClimateSeasonMargin, "climate_season_full must be above climate_season_margin");
        Need(d.ClimateSummerHot > d.ClimateSummerWarm, "climate_summer_hot must be above climate_summer_warm");
        Need(Pos(d.ClimateRainAmple) && NonNeg(d.ClimateRainPerC) && d.ClimateRainScant is > 0 and < 1, "need climate_rain_ample > 0, climate_rain_per_c >= 0, 0 < climate_rain_scant < 1");
        Need(d.ClimateMonsoonShare is > 0 and < 1 && double.IsFinite(d.ClimateMonsoonTemp), "climate_monsoon_share must be between 0 and 1");
        Need(double.IsFinite(d.ClimateFloodFail) && double.IsFinite(d.ClimateWetCool) && d.ClimateFailedYield is > 0 and < 1 && d.ClimateFrost < 0,
            "climate_flood_fail and climate_wet_cool must be numbers; 0 < climate_failed_yield < 1, climate_frost below zero");
        Need(d.ClimateVeilNotable > 0 && d.ClimateVeilMajor >= d.ClimateVeilNotable, "need 0 < climate_veil_notable <= climate_veil_major");
    }
}
