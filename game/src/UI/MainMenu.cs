using System.Globalization;
using System.Text;
using Godot;
using Sim;

namespace Game;

/// <summary>
/// The new-game screen, down the left side of the map: the world to play, the country (from a searchable list
/// or by clicking it on the map), and the buttons to play, observe, load a game or change mods.
/// </summary>
public partial class MainMenuPanel : PanelContainer
{
    public const int Width = 340;
    const int TextWidth = Width - 24;

    readonly List<(Button Button, string? Id)> worldButtons = new();
    Label worldInfo = null!, status = null!, matches = null!;
    LineEdit search = null!;
    Tree list = null!;
    VBoxContainer details = null!;
    Button play = null!;

    /// <summary>The game the list was built for; a new game (or world) rebuilds it.</summary>
    Simulation? listed;
    readonly List<(TreeItem Item, int Country, string Folded)> rows = new();
    int shownCountry = -2;
    // A world chosen in the menu loads a couple of frames later, so "Loading..." is drawn first.
    string? pendingWorld;
    int pendingFrames = -1;

    public override void _Ready()
    {
        Theme = ChronicleUi.Theme(); // the HUD theme plus text fields and lists
        SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        OffsetLeft = 8;
        OffsetTop = 8;
        OffsetRight = 8 + Width;
        OffsetBottom = -56; // above the map mode bar

        var title = Ui.Text("PROJECT 1337", 28, Ui.Gold);
        title.HorizontalAlignment = HorizontalAlignment.Center;

        var worldRow = new HFlowContainer();
        worldRow.AddThemeConstantOverride("h_separation", 6);
        worldRow.AddThemeConstantOverride("v_separation", 6);
        foreach (var w in Main.Worlds())
        {
            string? id = w?.Id;
            var b = Ui.Btn(Main.WorldName(w), () => ChooseWorld(id), w?.Description ?? Main.FictionalDescription);
            b.ToggleMode = true;
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            worldButtons.Add((b, id));
            worldRow.AddChild(b);
        }
        status = Ui.Text("", 13, Ui.Gold);
        status.Visible = false;
        worldInfo = Ui.Text("", 12, Ui.Dim, null, TextWidth);

        search = new LineEdit { PlaceholderText = "Search by name", ClearButtonEnabled = true };
        search.TextChanged += _ => Filter();
        search.TextSubmitted += _ => ChooseFirstMatch();
        list = new Tree
        {
            Columns = 2, HideRoot = true, SelectMode = Tree.SelectModeEnum.Row, FocusMode = FocusModeEnum.None,
            SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 120),
        };
        list.SetColumnExpand(1, false);
        list.SetColumnCustomMinimumWidth(1, 40);
        list.ItemMouseSelected += (_, button) => { if (button == (long)MouseButton.Left) ChooseSelected(); };
        matches = Ui.Text("", 11, Ui.Dim);

        details = Ui.Column(3);
        play = Ui.Btn("Play", () => Main.I.PlayAs(Main.I.MenuCountry), null, true);
        play.ClipText = true;
        play.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var buttons = new[]
        {
            Ui.Btn("Observe", () => Main.I.Observe(), "Let the AI play every country."),
            Ui.Btn("Load game", Dialogs.OpenLoad),
            Ui.Btn("Mods", Dialogs.OpenMods),
            Ui.Btn("Quit", () => Main.I.GetTree().Quit()),
        };
        foreach (var b in buttons) b.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        AddChild(Ui.Column(6,
            title,
            Ui.Header("World"), worldRow, status, worldInfo,
            new HSeparator(),
            Ui.Header("Country"),
            Ui.Text("Click it on the map, or find it here.", 12, Ui.Dim),
            search, list, matches,
            new HSeparator(),
            details, play, Ui.Row(6, buttons)));
    }

    /// <summary>Fills the search field (automated runs: --menu-search).</summary>
    public void SetSearch(string text)
    {
        search.Text = text;
        Filter();
    }

    public void Refresh()
    {
        if (!Visible) return;
        var main = Main.I;
        if (!ReferenceEquals(main.Sim, listed))
        {
            listed = main.Sim;
            ShowWorld();
            BuildList();
            shownCountry = -2;
        }
        if (main.MenuCountry != shownCountry)
        {
            shownCountry = main.MenuCountry;
            ShowDetails(shownCountry);
            SelectInList(shownCountry);
        }
    }

    public override void _Process(double delta)
    {
        if (pendingFrames < 0 || pendingFrames-- > 0) return;
        pendingFrames = -1;
        search.Text = "";
        Main.I.SetWorld(pendingWorld);
        status.Visible = false;
        foreach (var (b, _) in worldButtons) b.Disabled = false;
        listed = null; // rebuild for whatever world is now loaded
        ShowWorld();
        Main.I.Hud.MarkDirty();
    }

    // ------------------------------------------------------------------ world

    void ChooseWorld(string? id)
    {
        if (pendingFrames >= 0) return;
        string? current = Main.I.World?.Id;
        foreach (var (b, wid) in worldButtons) b.SetPressedNoSignal(wid == id);
        if (id == current) return;
        pendingWorld = id;
        pendingFrames = 2;
        status.Text = $"Loading {Main.WorldName(Main.Worlds().FirstOrDefault(w => w?.Id == id))}...";
        status.Visible = true;
        foreach (var (b, _) in worldButtons) b.Disabled = true;
    }

    void ShowWorld()
    {
        var main = Main.I;
        var sim = main.Sim;
        foreach (var (b, wid) in worldButtons) b.SetPressedNoSignal(wid == main.World?.Id);
        if (sim == null) return;
        int countries = sim.State.Countries.Count(c => c.Alive && sim.ProvincesOf(c.Id).Count > 0);
        int land = sim.Map.Provinces.Count(p => !p.Sea);
        worldInfo.Text = $"{main.World?.Description ?? Main.FictionalDescription}\n" +
                         $"{countries} countries, {land.ToString("N0", CultureInfo.InvariantCulture)} land provinces. {sim.Date}." +
                         (main.EnabledMods.Count > 0 ? $"  Mods: {string.Join(", ", main.EnabledMods)}" : "");
    }

    // ------------------------------------------------------------------ countries

    /// <summary>Every living country, largest first: name, province count and a swatch of its map colour.</summary>
    void BuildList()
    {
        list.Clear();
        rows.Clear();
        var sim = Main.I.Sim;
        if (sim == null) return;
        var root = list.CreateItem();
        var order = sim.State.Countries
            .Where(c => c.Alive && sim.ProvincesOf(c.Id).Count > 0)
            .OrderByDescending(c => sim.ProvincesOf(c.Id).Count).ThenBy(c => c.Name, StringComparer.Ordinal);
        foreach (var c in order)
        {
            int n = sim.ProvincesOf(c.Id).Count;
            var item = list.CreateItem(root);
            item.SetText(0, c.Name);
            item.SetIcon(0, SwatchIcon(Ui.Rgb(c.Color)));
            item.SetText(1, n.ToString(CultureInfo.InvariantCulture));
            item.SetTextAlignment(1, HorizontalAlignment.Right);
            item.SetCustomColor(1, Ui.Dim);
            string tip = $"{c.Name}: {n} province{(n == 1 ? "" : "s")}";
            item.SetTooltipText(0, tip);
            item.SetTooltipText(1, tip);
            rows.Add((item, c.Id, NameSearch.Fold(c.Name)));
        }
        Filter();
    }

    static ImageTexture SwatchIcon(Color c)
    {
        var img = Image.CreateEmpty(12, 12, false, Image.Format.Rgba8);
        img.Fill(new Color(0.08f, 0.07f, 0.06f));
        img.FillRect(new Rect2I(1, 1, 10, 10), c);
        return ImageTexture.CreateFromImage(img);
    }

    void Filter()
    {
        var words = NameSearch.Words(search.Text);
        int shown = 0;
        foreach (var r in rows)
        {
            bool v = NameSearch.Matches(r.Folded, words);
            r.Item.Visible = v;
            if (v) shown++;
        }
        matches.Text = words.Length == 0 ? $"{rows.Count} countries, largest first (provinces)"
            : shown == 0 ? "No country has that in its name."
            : $"{shown} of {rows.Count} countries";
        SelectInList(Main.I.MenuCountry);
    }

    void ChooseSelected()
    {
        var item = list.GetSelected();
        foreach (var r in rows)
            if (r.Item == item) { Main.I.MenuChoose(r.Country, true); return; }
    }

    void ChooseFirstMatch()
    {
        foreach (var r in rows)
            if (r.Item.Visible) { Main.I.MenuChoose(r.Country, true); return; }
    }

    void SelectInList(int country)
    {
        foreach (var r in rows)
        {
            if (r.Country != country || !r.Item.Visible) continue;
            r.Item.Select(0);
            list.ScrollToItem(r.Item, true);
            return;
        }
        list.DeselectAll();
    }

    void ShowDetails(int country)
    {
        Ui.Clear(details);
        var sim = Main.I.Sim;
        if (country < 0 || sim == null)
        {
            details.AddChild(Ui.Text("No country chosen. Choose one to play it, or observe the AI play them all.", 13, Ui.Dim, null, TextWidth));
            play.Text = "Play";
            play.Disabled = true;
            return;
        }
        var c = sim.C(country);
        var name = Ui.Text(c.Name, 19, Ui.Gold, null, TextWidth - 28);
        details.AddChild(Ui.Row(8, Ui.Swatch(Ui.Rgb(c.Color), 18), name));
        int regiments = sim.ArmiesOf(country).Sum(a => a.Regiments);
        details.AddChild(Ui.Text($"{sim.ProvincesOf(country).Count} provinces · {Ui.F(sim.CountryPopulation(country) / 1000, 2)}M people · " +
                                 $"income {Ui.F(c.LastIncome, 1)}/month · {regiments} regiments · " +
                                 $"{sim.Data.Cultures[c.PrimaryCulture].Name}, {sim.Data.Religions[c.Religion].Name}", 13, null, null, TextWidth));
        var neighbors = sim.NeighborCountries(country);
        if (neighbors.Count > 0)
            details.AddChild(Ui.Text($"Neighbours: {string.Join(", ", neighbors.Take(8).Select(sim.CountryName))}{(neighbors.Count > 8 ? ", ..." : "")}",
                                     12, Ui.Dim, null, TextWidth));
        play.Text = $"Play as {c.Name}";
        play.Disabled = false;
    }
}

/// <summary>Case- and accent-insensitive name search: "zurich" finds "Zürich", "lodz" finds "Łódź".</summary>
public static class NameSearch
{
    /// <summary>Lower case without accents; letters that do not decompose (ł, ø, æ, ß...) are spelled out.</summary>
    public static string Fold(string s)
    {
        string d;
        try { d = s.Normalize(NormalizationForm.FormD); }
        catch (Exception) { d = s; } // no Unicode tables: match without folding accents
        var sb = new StringBuilder(d.Length);
        foreach (char ch in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char c = char.ToLowerInvariant(ch);
            switch (c)
            {
                case 'ł': sb.Append('l'); break;
                case 'ø': sb.Append('o'); break;
                case 'đ' or 'ð': sb.Append('d'); break;
                case 'ħ': sb.Append('h'); break;
                case 'ı': sb.Append('i'); break;
                case 'æ': sb.Append("ae"); break;
                case 'œ': sb.Append("oe"); break;
                case 'ß': sb.Append("ss"); break;
                case 'þ': sb.Append("th"); break;
                case '‐' or '‑' or '‒' or '–' or '—': sb.Append('-'); break;
                case '‘' or '’' or '`': sb.Append('\''); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    /// <summary>The query's words, folded.</summary>
    public static string[] Words(string query) => Fold(query).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>True when every word occurs somewhere in the (folded) name.</summary>
    public static bool Matches(string foldedName, string[] words)
    {
        foreach (var w in words)
            if (!foldedName.Contains(w, StringComparison.Ordinal)) return false;
        return true;
    }
}
