using Godot;
using Sim;

namespace Game;

/// <summary>
/// What the chronicle and ledger panels share: their top-bar buttons (which also take the keys C and L, Escape to
/// close, and the automation flags), the panels themselves (built on first use), jumps to places, people and realms,
/// the panels' theme and the series colours of the ledger's charts.
/// </summary>
public static class ChronicleUi
{
    static ChroniclePanel? chronicle;
    static LedgerPanel? ledger;

    public static bool ChronicleOpen => chronicle != null && GodotObject.IsInstanceValid(chronicle) && chronicle.Visible;
    public static bool LedgerOpen => ledger != null && GodotObject.IsInstanceValid(ledger) && ledger.Visible;

    public static ChroniclePanel Chronicle
    {
        get
        {
            if (chronicle == null || !GodotObject.IsInstanceValid(chronicle)) Main.I.Hud.AddChild(chronicle = new ChroniclePanel());
            return chronicle;
        }
    }

    public static LedgerPanel Ledger
    {
        get
        {
            if (ledger == null || !GodotObject.IsInstanceValid(ledger)) Main.I.Hud.AddChild(ledger = new LedgerPanel());
            return ledger;
        }
    }

    /// <summary>The two top-bar buttons. The only thing the HUD needs to know about the chronicle.</summary>
    public static Control TopBarButtons() => new ChronicleButtons();

    public static void ToggleChronicle()
    {
        if (ChronicleOpen) { chronicle!.Visible = false; return; }
        if (LedgerOpen) ledger!.Visible = false;
        Chronicle.Open();
    }

    public static void ToggleLedger()
    {
        if (LedgerOpen) { ledger!.Visible = false; return; }
        if (ChronicleOpen) chronicle!.Visible = false;
        Ledger.Open();
    }

    public static bool CloseAll()
    {
        bool any = ChronicleOpen || LedgerOpen;
        if (ChronicleOpen) chronicle!.Visible = false;
        if (LedgerOpen) ledger!.Visible = false;
        return any;
    }

    // ------------------------------------------------------------------ jumps

    /// <summary>Selects a province and brings it into the part of the map the open panels leave visible.</summary>
    public static void JumpToProvince(int p)
    {
        var main = Main.I;
        if (p < 0 || p >= main.Sim.Map.Count) return;
        main.SelectProvince(p);
        var mp = main.Sim.Map.Provinces[p];
        var view = main.GetViewport().GetVisibleRect().Size;
        float left = main.Hud.Province.Visible ? main.Hud.Province.GetGlobalRect().End.X : 0;
        float right = view.X;
        if (ChronicleOpen) right = chronicle!.GetGlobalRect().Position.X;
        else if (main.Hud.Characters.Visible) right = main.Hud.Characters.GetGlobalRect().Position.X;
        if (right - left < 160) { left = 0; right = view.X; }
        float shift = (view.X / 2 - (left + right) / 2) / main.Camera.Zoom.X;
        main.Camera.FocusOn(new Vector2(mp.CenterX + shift, mp.CenterY));
    }

    public static void JumpToCountry(int c)
    {
        var sim = Main.I.Sim;
        if (c < 0 || c >= sim.State.Countries.Count) return;
        int cap = sim.C(c).Capital;
        if (cap >= 0 && sim.State.Provinces[cap].Owner == c) JumpToProvince(cap);
        else
        {
            var ps = sim.ProvincesOf(c);
            if (ps.Count > 0) JumpToProvince(ps[0]);
        }
    }

    public static void ShowCharacter(int id)
    {
        if (Main.I.Sim.Ch(id) != null) Main.I.Hud.Characters.Show(id);
    }

    // ------------------------------------------------------------------ look

    /// <summary>
    /// Eight series colours for the dark panel, in a fixed order (validated: lightness band, chroma, colour-blind and
    /// normal-vision separation of neighbours, 3:1 against the panel). A realm keeps its colour while it is shown.
    /// </summary>
    public static readonly Color[] Series =
    {
        new("#338ced"), new("#e76624"), new("#00a888"), new("#d28e05"),
        new("#e24d8b"), new("#0aac23"), new("#9887ef"), new("#eb6263"),
    };

    public static readonly Color Surface = new(0.13f, 0.11f, 0.09f);
    public static readonly Color Grid = new(0.27f, 0.23f, 0.18f);
    public static readonly Color Link = new(0.92f, 0.78f, 0.50f);

    static Theme? theme;

    /// <summary>The HUD theme plus the controls only these panels use: lists, text fields, drop-downs, tables, rich text.</summary>
    public static Theme Theme()
    {
        if (theme != null) return theme;
        var t = Ui.BuildTheme();
        var field = Ui.Box(new Color(0.08f, 0.07f, 0.06f), Ui.BorderColor, 1, 4, 8, 4);
        var fieldFocus = Ui.Box(new Color(0.08f, 0.07f, 0.06f), Ui.Gold, 1, 4, 8, 4);
        t.SetStylebox("normal", "LineEdit", field);
        t.SetStylebox("focus", "LineEdit", fieldFocus);
        t.SetColor("font_color", "LineEdit", Ui.TextColor);
        t.SetColor("font_placeholder_color", "LineEdit", new Color(Ui.Dim, 0.7f));
        t.SetColor("caret_color", "LineEdit", Ui.Gold);
        t.SetColor("selection_color", "LineEdit", new Color(Ui.Gold, 0.3f));

        foreach (var (state, bg, border) in new[]
                 {
                     ("normal", new Color(0.25f, 0.20f, 0.15f), Ui.BorderColor), ("hover", new Color(0.34f, 0.27f, 0.19f), Ui.Gold),
                     ("pressed", new Color(0.42f, 0.33f, 0.20f), Ui.Gold), ("hover_pressed", new Color(0.42f, 0.33f, 0.20f), Ui.Gold),
                     ("disabled", new Color(0.17f, 0.15f, 0.13f), new Color(0.33f, 0.29f, 0.24f)),
                 })
            t.SetStylebox(state, "OptionButton", Ui.Box(bg, border, 1, 4, 8, 3));
        t.SetStylebox("focus", "OptionButton", new StyleBoxEmpty());
        t.SetColor("font_color", "OptionButton", Ui.TextColor);
        t.SetColor("font_hover_color", "OptionButton", Ui.Gold);
        t.SetColor("font_pressed_color", "OptionButton", Ui.Gold);
        t.SetColor("font_hover_pressed_color", "OptionButton", Ui.Gold);

        t.SetStylebox("panel", "PopupMenu", Ui.Box(new Color(0.09f, 0.08f, 0.06f, 0.98f), Ui.BorderColor, 1, 4, 4, 4));
        t.SetStylebox("hover", "PopupMenu", Ui.Box(new Color(0.34f, 0.27f, 0.19f), new Color(0, 0, 0, 0), 0, 3, 4, 2));
        t.SetColor("font_color", "PopupMenu", Ui.TextColor);
        t.SetColor("font_hover_color", "PopupMenu", Ui.Gold);
        t.SetColor("font_disabled_color", "PopupMenu", Ui.Dim);
        t.SetColor("font_separator_color", "PopupMenu", Ui.Dim);

        // A list entry: a flat button that lights when chosen.
        t.SetTypeVariation("ListButton", "Button");
        t.SetStylebox("normal", "ListButton", Ui.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("hover", "ListButton", Ui.Box(new Color(1, 1, 1, 0.06f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("pressed", "ListButton", Ui.Box(new Color(0.42f, 0.33f, 0.20f, 0.55f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("hover_pressed", "ListButton", Ui.Box(new Color(0.42f, 0.33f, 0.20f, 0.7f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetColor("font_color", "ListButton", Ui.TextColor);
        t.SetColor("font_pressed_color", "ListButton", Ui.Gold);
        t.SetColor("font_hover_pressed_color", "ListButton", Ui.Gold);

        // A tab: a button joined to the panel below by its gold underline when chosen.
        t.SetTypeVariation("TabButton", "Button");
        t.SetStylebox("normal", "TabButton", Underline(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0)));
        t.SetStylebox("hover", "TabButton", Underline(new Color(1, 1, 1, 0.05f), new Color(Ui.Gold, 0.35f)));
        t.SetStylebox("pressed", "TabButton", Underline(new Color(0, 0, 0, 0), Ui.Gold));
        t.SetStylebox("hover_pressed", "TabButton", Underline(new Color(1, 1, 1, 0.05f), Ui.Gold));
        t.SetColor("font_color", "TabButton", Ui.Dim);
        t.SetColor("font_pressed_color", "TabButton", Ui.Gold);
        t.SetColor("font_hover_pressed_color", "TabButton", Ui.Gold);
        t.SetFontSize("font_size", "TabButton", 15);

        t.SetStylebox("panel", "Tree", Ui.Box(new Color(0.08f, 0.07f, 0.06f, 0.6f), new Color(Ui.BorderColor, 0.5f), 1, 4, 4, 4));
        t.SetStylebox("focus", "Tree", new StyleBoxEmpty());
        t.SetStylebox("selected", "Tree", Ui.Box(new Color(0.42f, 0.33f, 0.20f, 0.6f), new Color(0, 0, 0, 0), 0, 2, 0, 0));
        t.SetStylebox("selected_focus", "Tree", Ui.Box(new Color(0.42f, 0.33f, 0.20f, 0.6f), new Color(0, 0, 0, 0), 0, 2, 0, 0));
        t.SetStylebox("hovered", "Tree", Ui.Box(new Color(1, 1, 1, 0.05f), new Color(0, 0, 0, 0), 0, 2, 0, 0));
        t.SetStylebox("title_button_normal", "Tree", Ui.Box(new Color(0.18f, 0.15f, 0.12f), new Color(0, 0, 0, 0), 0, 0, 6, 4));
        t.SetStylebox("title_button_hover", "Tree", Ui.Box(new Color(0.26f, 0.21f, 0.16f), new Color(0, 0, 0, 0), 0, 0, 6, 4));
        t.SetStylebox("title_button_pressed", "Tree", Ui.Box(new Color(0.30f, 0.24f, 0.17f), new Color(0, 0, 0, 0), 0, 0, 6, 4));
        t.SetColor("title_button_color", "Tree", Ui.Gold);
        t.SetColor("font_color", "Tree", Ui.TextColor);
        t.SetColor("font_selected_color", "Tree", Ui.Gold);
        t.SetColor("guide_color", "Tree", new Color(1, 1, 1, 0.04f));
        t.SetConstant("v_separation", "Tree", 4);
        t.SetConstant("h_separation", "Tree", 10);
        t.SetConstant("draw_guides", "Tree", 1);
        t.SetConstant("item_margin", "Tree", 0);
        t.SetFontSize("title_button_font_size", "Tree", 13);

        t.SetIcon("checked", "CheckBox", CheckIcon(true, Ui.Gold));
        t.SetIcon("unchecked", "CheckBox", CheckIcon(false, Ui.Dim));
        t.SetIcon("checked_disabled", "CheckBox", CheckIcon(true, new Color(Ui.Gold, 0.4f)));
        t.SetIcon("unchecked_disabled", "CheckBox", CheckIcon(false, new Color(Ui.Dim, 0.35f)));

        t.SetColor("default_color", "RichTextLabel", Ui.TextColor);
        t.SetFontSize("normal_font_size", "RichTextLabel", 15);
        t.SetFontSize("bold_font_size", "RichTextLabel", 15);
        t.SetFontSize("italics_font_size", "RichTextLabel", 14);
        var font = ThemeDB.FallbackFont;
        t.SetFont("bold_font", "RichTextLabel", new FontVariation { BaseFont = font, VariationEmbolden = 0.7f });
        t.SetFont("italics_font", "RichTextLabel", new FontVariation { BaseFont = font, VariationTransform = new Transform2D(1, 0, 0.18f, 1, 0, 0) });
        t.SetConstant("line_separation", "RichTextLabel", 2);
        t.SetConstant("paragraph_separation", "RichTextLabel", 9);

        var grabber = Ui.Box(new Color(0.45f, 0.37f, 0.25f), new Color(0, 0, 0, 0), 0, 4, 0, 0);
        var grabberHover = Ui.Box(new Color(0.60f, 0.49f, 0.31f), new Color(0, 0, 0, 0), 0, 4, 0, 0);
        var track = Ui.Box(new Color(0, 0, 0, 0.25f), new Color(0, 0, 0, 0), 0, 4, 4, 4);
        foreach (var bar in new[] { "VScrollBar", "HScrollBar" })
        {
            t.SetStylebox("scroll", bar, track);
            t.SetStylebox("grabber", bar, grabber);
            t.SetStylebox("grabber_highlight", bar, grabberHover);
            t.SetStylebox("grabber_pressed", bar, grabberHover);
        }
        theme = t;
        return t;
    }

    /// <summary>A 16px box, outlined when off, filled with a dark tick when on: visible on the dark panels.</summary>
    static ImageTexture CheckIcon(bool on, Color color)
    {
        const int n = 16;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        img.Fill(new Color(0, 0, 0, 0));
        for (int i = 2; i <= 13; i++)
        {
            img.SetPixel(i, 2, color); img.SetPixel(i, 13, color);
            img.SetPixel(2, i, color); img.SetPixel(13, i, color);
        }
        if (on)
        {
            for (int x = 3; x <= 12; x++)
                for (int y = 3; y <= 12; y++) img.SetPixel(x, y, color);
            var ink = Surface;
            void Dot(int x, int y) { img.SetPixel(x, y, ink); img.SetPixel(x, y + 1, ink); }
            Dot(4, 7); Dot(5, 8); Dot(6, 9); Dot(7, 8); Dot(8, 7); Dot(9, 6); Dot(10, 5); Dot(11, 4);
        }
        return ImageTexture.CreateFromImage(img);
    }

    static StyleBoxFlat Underline(Color bg, Color line)
    {
        var s = Ui.Box(bg, line, 0, 0, 10, 4);
        s.BorderWidthBottom = 2;
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight = 3;
        return s;
    }

    /// <summary>A tab-like toggle in a group.</summary>
    public static Button Tab(string text, ButtonGroup group, Action onPress, string? tip = null)
    {
        var b = new Button
        {
            Text = text, ToggleMode = true, ButtonGroup = group, FocusMode = Control.FocusModeEnum.None,
            ThemeTypeVariation = "TabButton", TooltipText = tip ?? "",
        };
        b.Pressed += onPress;
        return b;
    }

    /// <summary>A flat, choosable list entry.</summary>
    public static Button ListButton(string text, Action onPress, string? tip = null, ButtonGroup? group = null)
    {
        var b = new Button
        {
            Text = text, ToggleMode = group != null, ButtonGroup = group, FocusMode = Control.FocusModeEnum.None,
            ThemeTypeVariation = "ListButton", Alignment = HorizontalAlignment.Left, TooltipText = tip ?? "",
        };
        b.Pressed += onPress;
        return b;
    }

    public static OptionButton Options() => new() { FocusMode = Control.FocusModeEnum.None, FitToLongestItem = false };

    /// <summary>The realms for a chooser: yours first, then the living by name, then the fallen.</summary>
    public static List<int> RealmsInOrder(Simulation sim)
    {
        int me = Main.I.Player;
        var living = new List<int>();
        var fallen = new List<int>();
        foreach (var c in sim.State.Countries)
        {
            if (c.Id == me) continue;
            (c.Alive ? living : fallen).Add(c.Id);
        }
        living.Sort((a, b) => string.CompareOrdinal(sim.CountryName(a), sim.CountryName(b)));
        fallen.Sort((a, b) => string.CompareOrdinal(sim.CountryName(a), sim.CountryName(b)));
        var all = new List<int>();
        if (me >= 0) all.Add(me);
        all.AddRange(living);
        all.AddRange(fallen);
        return all;
    }
}

/// <summary>
/// The top-bar buttons. Also listens for C (chronicle), L (ledger) and Escape (close), and opens a panel when the
/// game is started with "--chronicle[=annals|entries|world]" or "--ledger[=chart|table|series key]" (automation).
/// </summary>
public partial class ChronicleButtons : HBoxContainer
{
    string? openChronicle, openLedger;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        AddChild(Ui.Btn("Chronicle", ChronicleUi.ToggleChronicle, "The annals of your realm and of the world, and every recorded happening. (C)"));
        AddChild(Ui.Btn("Ledger", ChronicleUi.ToggleLedger, "The yearly figures of every realm, as charts and tables. (L)"));
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--chronicle" || arg.StartsWith("--chronicle=")) openChronicle = arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : "";
            if (arg == "--ledger" || arg.StartsWith("--ledger=")) openLedger = arg.Contains('=') ? arg[(arg.IndexOf('=') + 1)..] : "";
        }
    }

    public override void _Process(double delta)
    {
        if (openChronicle == null && openLedger == null) return;
        var main = Main.I;
        if (main.Sim == null || main.InMenu) return;
        if (openChronicle != null) { ChronicleUi.Chronicle.Open(openChronicle); openChronicle = null; }
        if (openLedger != null) { ChronicleUi.Ledger.Open(openLedger); openLedger = null; }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k || k.CtrlPressed || k.AltPressed || k.MetaPressed) return;
        var main = Main.I;
        if (main.Sim == null || main.InMenu || main.ModalCount > 0) return;
        switch (k.Keycode)
        {
            case Key.C: ChronicleUi.ToggleChronicle(); break;
            case Key.L: ChronicleUi.ToggleLedger(); break;
            case Key.Escape when ChronicleUi.CloseAll(): break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
}
