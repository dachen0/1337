using System.Globalization;
using Godot;

namespace Game;

/// <summary>Theme, colours and small widget helpers shared by every panel.</summary>
public static class Ui
{
    public static readonly Color TextColor = new(0.93f, 0.89f, 0.80f);
    public static readonly Color Dim = new(0.68f, 0.63f, 0.54f);
    public static readonly Color Gold = new(0.96f, 0.80f, 0.42f);
    public static readonly Color Good = new(0.55f, 0.86f, 0.45f);
    public static readonly Color Bad = new(0.96f, 0.47f, 0.40f);
    public static readonly Color PanelBg = new(0.13f, 0.11f, 0.09f, 0.94f);
    public static readonly Color BorderColor = new(0.55f, 0.44f, 0.27f);

    public static Theme BuildTheme()
    {
        var t = new Theme { DefaultFontSize = 14 };
        t.SetStylebox("panel", "PanelContainer", Box(PanelBg, BorderColor, 1, 6, 10, 8));
        t.SetStylebox("panel", "TooltipPanel", Box(new Color(0.07f, 0.06f, 0.05f, 0.97f), BorderColor, 1, 4, 10, 8));
        t.SetColor("font_color", "TooltipLabel", TextColor);
        t.SetFontSize("font_size", "TooltipLabel", 13);
        t.SetColor("font_color", "Label", TextColor);

        t.SetStylebox("normal", "Button", Box(new Color(0.25f, 0.20f, 0.15f), BorderColor, 1, 4, 8, 3));
        t.SetStylebox("hover", "Button", Box(new Color(0.34f, 0.27f, 0.19f), Gold, 1, 4, 8, 3));
        t.SetStylebox("pressed", "Button", Box(new Color(0.42f, 0.33f, 0.20f), Gold, 1, 4, 8, 3));
        t.SetStylebox("hover_pressed", "Button", Box(new Color(0.45f, 0.36f, 0.22f), Gold, 1, 4, 8, 3));
        t.SetStylebox("disabled", "Button", Box(new Color(0.17f, 0.15f, 0.13f, 0.9f), new Color(0.33f, 0.29f, 0.24f), 1, 4, 8, 3));
        t.SetStylebox("focus", "Button", new StyleBoxEmpty());
        t.SetColor("font_color", "Button", TextColor);
        t.SetColor("font_hover_color", "Button", Gold);
        t.SetColor("font_pressed_color", "Button", Gold);
        t.SetColor("font_hover_pressed_color", "Button", Gold);
        t.SetColor("font_disabled_color", "Button", new Color(0.52f, 0.48f, 0.42f));

        t.SetColor("font_color", "CheckBox", TextColor);
        t.SetColor("font_hover_color", "CheckBox", Gold);
        t.SetColor("font_pressed_color", "CheckBox", TextColor);
        t.SetColor("font_hover_pressed_color", "CheckBox", Gold);
        t.SetStylebox("focus", "CheckBox", new StyleBoxEmpty());
        foreach (var state in new[] { "normal", "pressed", "disabled" })
            t.SetStylebox(state, "CheckBox", Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 3, 4, 2));
        foreach (var state in new[] { "hover", "hover_pressed" })
            t.SetStylebox(state, "CheckBox", Box(new Color(1, 1, 1, 0.06f), new Color(0, 0, 0, 0), 0, 3, 4, 2));

        t.SetStylebox("background", "ProgressBar", Box(new Color(0.07f, 0.06f, 0.05f), BorderColor, 1, 2, 0, 0));
        t.SetStylebox("fill", "ProgressBar", Box(new Color(0.45f, 0.75f, 0.35f), new Color(0, 0, 0, 0), 0, 2, 0, 0));
        // A list entry: a flat button that lights when chosen.
        t.SetTypeVariation("ListButton", "Button");
        t.SetStylebox("normal", "ListButton", Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("hover", "ListButton", Box(new Color(1, 1, 1, 0.06f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("pressed", "ListButton", Box(new Color(0.42f, 0.33f, 0.20f, 0.55f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetStylebox("hover_pressed", "ListButton", Box(new Color(0.42f, 0.33f, 0.20f, 0.7f), new Color(0, 0, 0, 0), 0, 3, 8, 3));
        t.SetColor("font_color", "ListButton", TextColor);
        t.SetColor("font_pressed_color", "ListButton", Gold);
        t.SetColor("font_hover_pressed_color", "ListButton", Gold);

        // A tab: a button joined to the panel below by its gold underline when chosen.
        t.SetTypeVariation("TabButton", "Button");
        t.SetStylebox("normal", "TabButton", Underline(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0)));
        t.SetStylebox("hover", "TabButton", Underline(new Color(1, 1, 1, 0.05f), new Color(Gold, 0.35f)));
        t.SetStylebox("pressed", "TabButton", Underline(new Color(0, 0, 0, 0), Gold));
        t.SetStylebox("hover_pressed", "TabButton", Underline(new Color(1, 1, 1, 0.05f), Gold));
        t.SetColor("font_color", "TabButton", Dim);
        t.SetColor("font_pressed_color", "TabButton", Gold);
        t.SetColor("font_hover_pressed_color", "TabButton", Gold);
        t.SetFontSize("font_size", "TabButton", 15);

        t.SetConstant("separation", "HSeparator", 10);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(0.55f, 0.44f, 0.27f, 0.5f), Thickness = 1 });
        return t;
    }

    public static StyleBoxFlat Underline(Color bg, Color line)
    {
        var s = Box(bg, line, 0, 0, 10, 4);
        s.BorderWidthBottom = 2;
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight = 3;
        return s;
    }

    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth, int radius, float padH, float padV)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        s.SetBorderWidthAll(borderWidth);
        s.SetCornerRadiusAll(radius);
        s.ContentMarginLeft = s.ContentMarginRight = padH;
        s.ContentMarginTop = s.ContentMarginBottom = padV;
        return s;
    }

    public static Label Text(string text, int size = 0, Color? color = null, string? tip = null, int width = 0)
    {
        var l = new Label { Text = text };
        if (size > 0) l.AddThemeFontSizeOverride("font_size", size);
        if (color.HasValue) l.AddThemeColorOverride("font_color", color.Value);
        if (!string.IsNullOrEmpty(tip)) { l.TooltipText = tip; l.MouseFilter = Control.MouseFilterEnum.Pass; }
        if (width > 0)
        {
            l.CustomMinimumSize = new Vector2(width, 0);
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        return l;
    }

    public static Button Btn(string text, Action onPress, string? tip = null, bool disabled = false)
    {
        var b = new Button { Text = text, Disabled = disabled, FocusMode = Control.FocusModeEnum.None };
        b.Pressed += onPress;
        if (!string.IsNullOrEmpty(tip)) b.TooltipText = tip;
        return b;
    }

    /// <summary>A row of controls; null ones are left out (e.g. a help link when there is no help).</summary>
    public static HBoxContainer Row(int separation, params Control?[] children)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", separation);
        foreach (var c in children) if (c != null) h.AddChild(c);
        return h;
    }

    public static VBoxContainer Column(int separation, params Control[] children)
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", separation);
        foreach (var c in children) v.AddChild(c);
        return v;
    }

    public static ColorRect Swatch(Color c, int size = 14) =>
        new() { Color = c, CustomMinimumSize = new Vector2(size, size), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };

    public static Control Spacer() => new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };

    public static Label Header(string text) => Text(text, 15, Gold);

    public static void Clear(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            n.RemoveChild(c);
            c.QueueFree();
        }
    }

    public static Color Rgb(uint rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

    /// <summary>Red → yellow → green for 0..1.</summary>
    public static Color Gradient(double v)
    {
        float x = (float)Math.Clamp(v, 0, 1);
        var low = new Color(0.80f, 0.33f, 0.27f);
        var mid = new Color(0.93f, 0.82f, 0.40f);
        var high = new Color(0.30f, 0.65f, 0.32f);
        return x < 0.5f ? low.Lerp(mid, x * 2) : mid.Lerp(high, (x - 0.5f) * 2);
    }

    public static string F(double v, int decimals = 1) => v.ToString("F" + decimals, CultureInfo.InvariantCulture);
    /// <summary>"+3.5", "-2.0"; a value that rounds to zero is "+0", never "+-0" or "-0".</summary>
    public static string Signed(double v, int decimals = 1)
    {
        double r = Math.Round(v, decimals);
        if (r == 0) r = 0; // drops the sign of -0
        return (r >= 0 ? "+" : "") + F(r, decimals);
    }
    public static string Pct(double v) => (v * 100).ToString("F0", CultureInfo.InvariantCulture) + "%";

    /// <summary>Men or pops as "12.3k".</summary>
    public static string K(double v) => v >= 1000 ? F(v / 1000, v >= 100000 ? 0 : 1) + "k" : F(v, 0);
}
