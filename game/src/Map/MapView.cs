using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

public enum MapMode { Political, Terrain, Population, Culture, Religion, Goods, Economy, Diplomacy, Supply, Devastation, Disease, Harvest, Climate, Rainfall, Trade, Grip, Holders, Sea }

/// <summary>
/// The province map: one sprite drawn by map.gdshader. Static textures (province ids, heightmap) are
/// built once per data load; small per-province lookup textures are rewritten when the game changes.
/// </summary>
public partial class MapView : Node2D
{
    public MapMode Mode { get; private set; } = MapMode.Political;
    public int Width, Height;
    public MapLabels Labels = null!;
    public RiverLayer Rivers = null!;
    public FleetLayer Fleets = null!;

    Sprite2D sprite = null!;
    ShaderMaterial mat = null!;
    ImageTexture? paletteTex, ownersTex, flagsTex, countryTex;
    byte[] palette = Array.Empty<byte>(), owners = Array.Empty<byte>(), flags = Array.Empty<byte>(), countryColors = Array.Empty<byte>();
    int lutRows, countryRows;
    GameData? data;
    Simulation? sim;
    int seenOwnership = -1, seenDiplomacy = -1, seenEconomy = -1, seenFocus = -2;
    int seenDisease = -1, seenDiseaseDay;
    int seenFleet = -1, seenSeaDay;
    bool dirty = true;
    long seenCampaign = -1;
    readonly HashSet<int> highlight = new();
    HashSet<int> focusNeighbors = new();
    double time;

    public override void _Ready()
    {
        sprite = new Sprite2D { Centered = false, TextureFilter = TextureFilterEnum.Linear };
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/map.gdshader") };
        sprite.Material = mat;
        AddChild(sprite);
        Rivers = new RiverLayer();
        AddChild(Rivers);
        AddChild(new TradeLayer()); // markets: trade along the links in the Trade map mode
        Labels = new MapLabels();
        AddChild(Labels);
        Fleets = new FleetLayer(); // the sea: fleets in every map mode, above the labels
        AddChild(Fleets);
    }

    public void LoadStatic(GameData d)
    {
        data = d;
        var map = d.Map;
        Width = map.Width;
        Height = map.Height;
        var ids = new byte[map.Width * map.Height * 2];
        var px = map.Pixels;
        System.Threading.Tasks.Parallel.For(0, map.Height, y =>
        {
            int row = y * map.Width;
            for (int x = 0; x < map.Width; x++)
            {
                int i = row + x;
                ids[i * 2] = (byte)(px[i] & 255);
                ids[i * 2 + 1] = (byte)(px[i] >> 8);
            }
        });
        var idTex = ImageTexture.CreateFromImage(Image.CreateFromData(map.Width, map.Height, false, Image.Format.Rg8, ids));

        var heightImg = new Image();
        heightImg.LoadPngFromBuffer(d.Source.ReadBytes("map/heightmap.png"));
        if (heightImg.GetFormat() != Image.Format.L8) heightImg.Convert(Image.Format.L8);
        var heightTex = ImageTexture.CreateFromImage(heightImg);
        sprite.Texture = heightTex;
        sprite.Scale = new Vector2((float)map.Width / heightImg.GetWidth(), (float)map.Height / heightImg.GetHeight());

        lutRows = (map.Count + 255) / 256;
        palette = new byte[256 * lutRows * 4];
        owners = new byte[256 * lutRows * 4];
        flags = new byte[256 * lutRows * 4];
        for (int p = 0; p < map.Count; p++) flags[p * 4] = map.Provinces[p].Sea ? (byte)255 : (byte)0;
        paletteTex = ImageTexture.CreateFromImage(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, palette));
        ownersTex = ImageTexture.CreateFromImage(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, owners));
        flagsTex = ImageTexture.CreateFromImage(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, flags));

        mat.SetShaderParameter("id_map", idTex);
        mat.SetShaderParameter("palette", paletteTex);
        mat.SetShaderParameter("owners", ownersTex);
        mat.SetShaderParameter("flags", flagsTex);
        mat.SetShaderParameter("map_size", new Vector2(map.Width, map.Height));
        mat.SetShaderParameter("sea_level", 100.5f / 255f);
        Labels.BuildProvinceNames(d);
        Rivers.Build(map.Geography);
    }

    public void Bind(Simulation s)
    {
        sim = s;
        BindCountries(s);
        highlight.Clear();
        seenOwnership = -1;
        dirty = true;
    }

    /// <summary>Sizes the country colour table; again when countries are born (a revolt makes one).</summary>
    void BindCountries(Simulation s)
    {
        boundCountries = s.State.Countries.Count;
        countryRows = (s.State.Countries.Count + 255) / 256;
        countryColors = new byte[256 * countryRows * 4];
        countryTex = ImageTexture.CreateFromImage(Image.CreateFromData(256, countryRows, false, Image.Format.Rgba8, countryColors));
        mat.SetShaderParameter("country_colors", countryTex);
    }

    int boundCountries, seenRealm = -1;

    public void SetMode(MapMode m)
    {
        Mode = m;
        dirty = true;
    }

    public void SetSelected(int province) => mat.SetShaderParameter("selected_id", province);
    public void SetHover(int province) => mat.SetShaderParameter("hover_id", province);

    public void SetHighlight(IEnumerable<int> provinces)
    {
        highlight.Clear();
        foreach (int p in provinces) highlight.Add(p);
        dirty = true;
    }

    public void MarkDirty() => dirty = true;

    public Vector2 ScreenToWorld(Vector2 screen) => GetGlobalTransformWithCanvas().AffineInverse() * screen;
    public Vector2 WorldToScreen(Vector2 world) => GetGlobalTransformWithCanvas() * world;

    public override void _Process(double delta)
    {
        time += delta;
        mat.SetShaderParameter("time_s", (float)time);
        mat.SetShaderParameter("zoom", Main.I.Camera.Zoom.X);
        Rivers.SetZoom(Main.I.Camera.Zoom.X);
        if (sim == null || data == null) return;
        int focus = Main.I.FocusCountry;
        bool ownershipChanged = sim.OwnershipVersion != seenOwnership;
        if (Mode == MapMode.Disease && sim.DiseaseVersion != seenDisease && (Math.Abs(sim.State.Day - seenDiseaseDay) >= 3 || Main.I.Paused))
        { seenDisease = sim.DiseaseVersion; seenDiseaseDay = sim.State.Day; dirty = true; }
        // The sea: command follows the fleets' moves, blockades and piracy the days; repaint every few days at most.
        if (Mode == MapMode.Sea && (sim.FleetVersion != seenFleet || Math.Abs(sim.State.Day - seenSeaDay) >= 10)
            && (Math.Abs(sim.State.Day - seenSeaDay) >= 2 || Main.I.Paused))
        { seenFleet = sim.FleetVersion; seenSeaDay = sim.State.Day; dirty = true; }
        long campaignKey = Mode is MapMode.Supply or MapMode.Devastation ? CampaignUi.RepaintKey(sim, Main.I.SelectedArmy) : 0;
        if (!dirty && !ownershipChanged && sim.DiplomacyVersion == seenDiplomacy && focus == seenFocus && campaignKey == seenCampaign
            && (sim.EconomyVersion == seenEconomy || Mode is MapMode.Political or MapMode.Terrain or MapMode.Goods or MapMode.Climate or MapMode.Rainfall)
            && (Mode is not (MapMode.Grip or MapMode.Holders) || sim.RealmVersion == seenRealm))
            return;
        seenCampaign = campaignKey;
        long perf = Perf.Start();
        if (ownershipChanged) { Labels.RebuildCountries(sim); Perf.End("labels.rebuild", perf); perf = Perf.Start(); }
        seenOwnership = sim.OwnershipVersion;
        seenDiplomacy = sim.DiplomacyVersion;
        seenEconomy = sim.EconomyVersion;
        seenFocus = focus;
        seenRealm = sim.RealmVersion;
        dirty = false;
        UpdateTextures(focus);
        Perf.End("map.textures", perf);
    }

    void UpdateTextures(int focus)
    {
        var s = sim!;
        var map = data!.Map;
        if (s.State.Countries.Count > 256 * countryRows) BindCountries(s);
        focusNeighbors = focus >= 0 ? new HashSet<int>(s.NeighborCountries(focus)) : new HashSet<int>();
        if (Mode is MapMode.Population or MapMode.Economy) scaleMax = Percentile95(s, map);
        if (Mode == MapMode.Diplomacy) PrepareDiplomacy(s, focus);
        foreach (var c in s.State.Countries) Put(countryColors, c.Id, Ui.Rgb(c.Color));
        for (int p = 0; p < map.Count; p++)
        {
            var ps = s.State.Provinces[p];
            int o = ps.Owner + 1, c = ps.Controller + 1;
            owners[p * 4] = (byte)(o & 255); owners[p * 4 + 1] = (byte)(o >> 8);
            owners[p * 4 + 2] = (byte)(c & 255); owners[p * 4 + 3] = (byte)(c >> 8);
            flags[p * 4 + 1] = highlight.Contains(p) ? (byte)255 : (byte)0;
            Put(palette, p, ProvinceColor(s, p, focus));
        }
        countryTex!.Update(Image.CreateFromData(256, countryRows, false, Image.Format.Rgba8, countryColors));
        ownersTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, owners));
        flagsTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, flags));
        paletteTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, palette));
    }

    double scaleMax = 1;

    double ProvinceValue(Simulation s, int p) =>
        Mode == MapMode.Population ? s.TotalPop(p) : s.CrownRevenue(p);

    /// <summary>Gradient modes are scaled to the current world, so the colours stay informative as it grows.</summary>
    double Percentile95(Simulation s, Sim.Map.MapData map)
    {
        var values = new List<double>(map.Count);
        for (int p = 0; p < map.Count; p++)
            if (!map.Provinces[p].Sea && s.State.Provinces[p].Owner >= 0) values.Add(ProvinceValue(s, p));
        if (values.Count == 0) return 1;
        values.Sort();
        return Math.Max(1e-6, values[(int)(values.Count * 0.95)]);
    }

    static void Put(byte[] buf, int i, Color c)
    {
        buf[i * 4] = (byte)(Mathf.Clamp(c.R, 0, 1) * 255);
        buf[i * 4 + 1] = (byte)(Mathf.Clamp(c.G, 0, 1) * 255);
        buf[i * 4 + 2] = (byte)(Mathf.Clamp(c.B, 0, 1) * 255);
        buf[i * 4 + 3] = (byte)(Mathf.Clamp(c.A, 0, 1) * 255);
    }

    static readonly Color Unowned = new(0.80f, 0.76f, 0.64f);
    static readonly Color Water = new(0, 0, 0, 0);

    Color ProvinceColor(Simulation s, int p, int focus)
    {
        var pd = s.Map.Provinces[p];
        var ps = s.State.Provinces[p];
        if (pd.Sea) return Mode == MapMode.Sea ? SeaUi.MapColor(s, p) : Water;
        switch (Mode)
        {
            case MapMode.Political:
                return ps.Owner >= 0 ? Ui.Rgb(s.C(ps.Owner).Color) : Unowned;
            case MapMode.Terrain:
                return Ui.Rgb(s.TerrainOf(p).Rgb);
            case MapMode.Population:
                return Ui.Gradient(Math.Sqrt(ProvinceValue(s, p) / scaleMax));
            case MapMode.Culture:
            {
                var (cul, _) = s.MajorityOf(p);
                return cul >= 0 ? Ui.Rgb(s.Data.Cultures[cul].Rgb) : Unowned;
            }
            case MapMode.Religion:
            {
                var (_, rel) = s.MajorityOf(p);
                return rel >= 0 ? Ui.Rgb(s.Data.Religions[rel].Rgb) : Unowned;
            }
            case MapMode.Goods:
                return s.GoodsOf(p) is { } g ? Ui.Rgb(g.Rgb) : Unowned;
            case MapMode.Economy:
                return ps.Owner >= 0 ? Ui.Gradient(Math.Sqrt(ProvinceValue(s, p) / scaleMax)) : Unowned;
            case MapMode.Supply:
                return CampaignUi.SupplyColor(s, p, Main.I.SelectedArmy >= 0 ? s.FindArmy(Main.I.SelectedArmy) : null);
            case MapMode.Devastation:
                return CampaignUi.DevastationColor(s, p);
            case MapMode.Disease:
                return DiseasePanel.MapColor(s, p);
            case MapMode.Harvest:
            {
                // This year's harvest against normal; famine overrides it.
                if (ps.Owner < 0 || s.TotalPop(p) <= 0) return Unowned;
                if (ps.Hunger >= s.D.FamineThreshold) return new Color(0.42f, 0.08f, 0.14f);
                return Ui.Gradient((ps.HarvestFactor - 0.6) / 0.8);
            }
            case MapMode.Climate:
                return GeoUi.ClimateColor(s, p);
            case MapMode.Rainfall:
                return GeoUi.RainColor(s, p);
            case MapMode.Trade:
                return TradeUi.MapColor(s, p);
            case MapMode.Sea:
                return SeaUi.MapColor(s, p);
            case MapMode.Diplomacy:
                return DiplomacyColor(s, p, ps.Owner, focus);
            case MapMode.Grip:
            case MapMode.Holders:
                return RealmColor(s, p);
        }
        return Unowned;
    }

    // ------------------------------------------------------------------ diplomacy mode

    Color[] relationColor = Array.Empty<Color>();
    bool[] dynasticClaim = Array.Empty<bool>();

    /// <summary>One colour per country for the focus country's relations, worked out once per refresh.</summary>
    void PrepareDiplomacy(Simulation s, int focus)
    {
        int n = s.State.Countries.Count;
        relationColor = new Color[n];
        dynasticClaim = new bool[n];
        if (focus < 0) return;
        for (int c = 0; c < n; c++)
        {
            if (!s.State.Countries[c].Alive) continue;
            dynasticClaim[c] = c != focus && s.DynasticClaim(focus, c) != null;
            relationColor[c] =
                c == focus ? new Color(0.35f, 0.70f, 0.38f)
                : s.OverlordOf(c) == focus ? new Color(0.58f, 0.80f, 0.50f)
                : s.OverlordOf(focus) == c ? new Color(0.60f, 0.45f, 0.75f)
                : s.AtWar(focus, c) ? new Color(0.85f, 0.30f, 0.25f)
                : s.SameSide(focus, c) ? new Color(0.30f, 0.68f, 0.72f)
                : s.Allied(focus, c) ? new Color(0.32f, 0.50f, 0.86f)
                : s.GuaranteeBy(focus, c) != null || s.GuaranteeBy(c, focus) != null ? new Color(0.58f, 0.72f, 0.92f)
                : s.TruceBetween(focus, c) != null ? new Color(0.92f, 0.68f, 0.30f)
                : Neutral(s.Opinion(c, focus), focusNeighbors.Contains(c));
        }
    }

    /// <summary>Grey, tinted a little toward green or red by the country's opinion of the focus country.</summary>
    static Color Neutral(double opinion, bool neighbour)
    {
        var grey = neighbour ? new Color(0.72f, 0.69f, 0.62f) : new Color(0.80f, 0.77f, 0.70f);
        float t = (float)Math.Clamp(Math.Abs(opinion) / 100, 0, 1) * 0.45f;
        return grey.Lerp(opinion >= 0 ? new Color(0.55f, 0.75f, 0.50f) : new Color(0.80f, 0.50f, 0.45f), t);
    }

    Color DiplomacyColor(Simulation s, int p, int owner, int focus)
    {
        if (focus < 0 || owner < 0 || owner >= relationColor.Length) return new Color(0.78f, 0.75f, 0.68f);
        var col = relationColor[owner];
        // Land the focus country claims, unless it is already at war over it.
        if (owner != focus && !s.AtWar(focus, owner) && (dynasticClaim[owner] || s.LostClaim(focus, p) || s.CulturalClaims(focus).Contains(p)))
            return col.Lerp(new Color(0.88f, 0.45f, 0.62f), 0.7f);
        return col;
    }
}
