using Godot;
using Sim;
using Sim.Data;
using Sim.State;

namespace Game;

/// <summary>
/// The first map modes, by name: their ids in the registry (CoreModes.cs and the systems' UI files). New modes need no
/// entry here; a mode is chosen by its string id (<c>--mode=</c>, <see cref="MapView.SetMode(string)"/>).
/// </summary>
public enum MapMode { Political, Terrain, Population, Culture, Religion, Goods, Economy, Diplomacy, Supply, Devastation, Disease, Harvest, Climate, Rainfall, Trade }

/// <summary>
/// The province map: one sprite drawn by map.gdshader. Static textures (province ids, heightmap) are
/// built once per data load; small per-province lookup textures are rewritten when the game changes.
/// </summary>
public partial class MapView : Node2D
{
    /// <summary>The map mode shown (its registry entry, <see cref="UiRegistry.MapModes"/>).</summary>
    public MapModeSpec ModeSpec { get; private set; } = null!;
    public string ModeId => ModeSpec.Id;
    public bool Is(MapMode m) => ModeSpec.Id == m.ToString();
    public int Width, Height;
    /// <summary>Counts repaints of the map colours (the legend rebuilds with them).</summary>
    public int Repaints { get; private set; }
    /// <summary>What the last repaint saw: the legend is built from the same context.</summary>
    public MapContext Context => ctx;
    public MapLabels Labels = null!;
    public RiverLayer Rivers = null!;

    Sprite2D sprite = null!;
    ShaderMaterial mat = null!;
    ImageTexture? paletteTex, ownersTex, flagsTex, countryTex;
    byte[] palette = Array.Empty<byte>(), owners = Array.Empty<byte>(), flags = Array.Empty<byte>(), countryColors = Array.Empty<byte>();
    int lutRows, countryRows;
    GameData? data;
    Simulation? sim;
    int seenOwnership = -1, seenDiplomacy = -1, seenEconomy = -1, seenFocus = -2, seenCharacters = -1;
    long seenKey = long.MinValue;
    int seenKeyDay;
    bool dirty = true;
    readonly HashSet<int> highlight = new();
    readonly MapContext ctx = new();
    double time;

    public override void _Ready()
    {
        sprite = new Sprite2D { Centered = false, TextureFilter = TextureFilterEnum.Linear };
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/map.gdshader") };
        sprite.Material = mat;
        AddChild(sprite);
        Rivers = new RiverLayer();
        AddChild(Rivers);
        foreach (var layer in UiRegistry.I.MapLayers) AddChild(layer.Create()); // e.g. trade lines (TradeUi.cs)
        ModeSpec = UiRegistry.I.MapModes[0];
        Labels = new MapLabels();
        AddChild(Labels);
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
        // A map that wraps (the whole globe): one sprite over three map widths, -W to 2W, the shader taking x round
        // the globe (MapWrap); the camera stays within [0, W) and the view within [-W/2, 3W/2].
        MapWrap.Width = map.WrapsX ? map.Width : 0;
        sprite.RegionEnabled = map.WrapsX;
        sprite.TextureRepeat = map.WrapsX ? TextureRepeatEnum.Enabled : TextureRepeatEnum.ParentNode;
        if (map.WrapsX) sprite.RegionRect = new Rect2(-heightImg.GetWidth(), 0, 3 * heightImg.GetWidth(), heightImg.GetHeight());
        sprite.Position = new Vector2(map.WrapsX ? -map.Width : 0, 0);
        mat.SetShaderParameter("wrap_x", map.WrapsX);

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
        countryRows = (s.State.Countries.Count + 255) / 256;
        countryColors = new byte[256 * countryRows * 4];
        countryTex = ImageTexture.CreateFromImage(Image.CreateFromData(256, countryRows, false, Image.Format.Rgba8, countryColors));
        mat.SetShaderParameter("country_colors", countryTex);
    }

    public void SetMode(MapMode m) => SetMode(m.ToString());

    /// <summary>Shows a registered map mode by id (any case); unknown ids are ignored with a warning.</summary>
    public void SetMode(string id)
    {
        var spec = UiRegistry.I.FindMode(id);
        if (spec == null) { GD.PushWarning($"No map mode '{id}'"); return; }
        ModeSpec = spec;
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
    /// <summary>A map point on screen; on a map that wraps, at its copy nearest the camera (<see cref="MapWrap"/>).</summary>
    public Vector2 WorldToScreen(Vector2 world) => GetGlobalTransformWithCanvas() * MapWrap.NearCamera(world);

    public override void _Process(double delta)
    {
        time += delta;
        mat.SetShaderParameter("time_s", (float)time);
        mat.SetShaderParameter("zoom", Main.I.Camera.Zoom.X);
        Rivers.SetZoom(Main.I.Camera.Zoom.X);
        if (sim == null || data == null) return;
        int focus = Main.I.FocusCountry;
        var spec = ModeSpec;
        bool ownershipChanged = sim.OwnershipVersion != seenOwnership;
        if (spec.RepaintKey != null)
        {
            long key = spec.RepaintKey(sim);
            if (key != seenKey && (spec.RepaintEveryDays <= 0 || Math.Abs(sim.State.Day - seenKeyDay) >= spec.RepaintEveryDays || Main.I.Paused))
                dirty = true;
        }
        if (!dirty && !ownershipChanged && sim.DiplomacyVersion == seenDiplomacy && focus == seenFocus
            && ((spec.Depends & MapDeps.Economy) == 0 || sim.EconomyVersion == seenEconomy)
            && ((spec.Depends & MapDeps.Characters) == 0 || sim.CharacterVersion == seenCharacters))
            return;
        long perf = Perf.Start();
        if (ownershipChanged) { Labels.RebuildCountries(sim); Perf.End("labels.rebuild", perf); perf = Perf.Start(); }
        seenOwnership = sim.OwnershipVersion;
        seenDiplomacy = sim.DiplomacyVersion;
        seenEconomy = sim.EconomyVersion;
        seenCharacters = sim.CharacterVersion;
        seenFocus = focus;
        if (spec.RepaintKey != null) { seenKey = spec.RepaintKey(sim); seenKeyDay = sim.State.Day; }
        dirty = false;
        UpdateTextures(focus);
        Perf.End("map.textures", perf);
    }

    void UpdateTextures(int focus)
    {
        Repaints++;
        var s = sim!;
        var map = data!.Map;
        var spec = ModeSpec;
        var main = Main.I;
        if (s.State.Countries.Count > 256 * countryRows) BindCountries(s);
        ctx.Sim = s;
        ctx.Focus = focus;
        ctx.Player = main.Player;
        ctx.SelectedProvince = main.SelectedProvince;
        ctx.Army = main.SelectedArmy >= 0 ? s.FindArmy(main.SelectedArmy) : null;
        spec.Prepare?.Invoke(ctx);
        foreach (var c in s.State.Countries) Put(countryColors, c.Id, Ui.Rgb(c.Color));
        for (int p = 0; p < map.Count; p++)
        {
            var ps = s.State.Provinces[p];
            int o = ps.Owner + 1, c = ps.Controller + 1;
            owners[p * 4] = (byte)(o & 255); owners[p * 4 + 1] = (byte)(o >> 8);
            owners[p * 4 + 2] = (byte)(c & 255); owners[p * 4 + 3] = (byte)(c >> 8);
            flags[p * 4 + 1] = highlight.Contains(p) ? (byte)255 : (byte)0;
            Put(palette, p, map.Provinces[p].Sea ? Water : KnownWorldUi.Fog(ctx, spec, p, spec.Color(ctx, p))); // known world (KW1): the player's map by grade
        }
        countryTex!.Update(Image.CreateFromData(256, countryRows, false, Image.Format.Rgba8, countryColors));
        ownersTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, owners));
        flagsTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, flags));
        paletteTex!.Update(Image.CreateFromData(256, lutRows, false, Image.Format.Rgba8, palette));
    }

    static void Put(byte[] buf, int i, Color c)
    {
        buf[i * 4] = (byte)(Mathf.Clamp(c.R, 0, 1) * 255);
        buf[i * 4 + 1] = (byte)(Mathf.Clamp(c.G, 0, 1) * 255);
        buf[i * 4 + 2] = (byte)(Mathf.Clamp(c.B, 0, 1) * 255);
        buf[i * 4 + 3] = (byte)(Mathf.Clamp(c.A, 0, 1) * 255);
    }

    /// <summary>Land nobody owns, or a province a mode has nothing to say about.</summary>
    public static readonly Color Unowned = new(0.80f, 0.76f, 0.64f);
    static readonly Color Water = new(0, 0, 0, 0);
}
