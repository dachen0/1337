using System.Globalization;
using System.Text;
using Godot;
using Sim;

namespace Game;

/// <summary>
/// Developer console (PLAN.md §9), toggled with the ` key. Commands change the state directly, bypassing the
/// rules, so they are for testing only: `help` lists them.
/// </summary>
public partial class DebugConsole : PanelContainer
{
    LineEdit input = null!;
    RichTextLabel output = null!;
    readonly List<string> history = new();
    int historyPos;

    static readonly (string Name, string Args, string Help)[] Commands =
    {
        ("help", "", "List commands."),
        ("tick", "[days=1]", "Advance the simulation (no rendering in between)."),
        ("money", "<amount> [tag]", "Add gold to a country (default: yours)."),
        ("own", "<province> [tag]", "Give a province (id or name) to a country, owner and controller."),
        ("observe", "", "Stop playing a country; the AI plays everyone."),
        ("play", "<tag>", "Play as another country."),
        ("find", "<text>", "Find provinces and countries by name."),
        ("info", "<province>", "Owner, controller, pops and buildings of a province."),
        ("hash", "", "State hash (determinism checks)."),
        ("events", "", "Pending scheduled events by kind."),
        ("speed", "<1-5>", "Set game speed."),
        ("lords", "[tag]", "A realm's lords: id, house, lands, loyalty, dues paid, men (default: yours)."),
        ("revolt", "<lord id>", "Make a lord rise in revolt now, with the lords who would join it."),
        ("clear", "", "Clear this console."),
    };

    public override void _Ready()
    {
        AnchorLeft = 0; AnchorRight = 1; AnchorTop = 0; AnchorBottom = 0;
        OffsetLeft = 410; OffsetRight = -10; OffsetTop = 50; OffsetBottom = 50 + 300;
        Visible = false;
        output = new RichTextLabel { BbcodeEnabled = false, ScrollFollowing = true, SizeFlagsVertical = SizeFlags.ExpandFill, SelectionEnabled = true };
        output.AddThemeFontSizeOverride("normal_font_size", 13);
        input = new LineEdit { PlaceholderText = "command (help for a list)" };
        input.TextSubmitted += Submit;
        input.GuiInput += OnInputKey;
        var col = Ui.Column(4, output, input);
        col.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(col);
        Print("Debug console. Type help for commands. These bypass the game rules.");
    }

    public void Toggle()
    {
        Visible = !Visible;
        if (Visible) input.GrabFocus();
        else input.ReleaseFocus();
    }

    void OnInputKey(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true } k) return;
        if (k.Keycode == Key.Up && history.Count > 0)
        {
            historyPos = Math.Max(0, historyPos - 1);
            input.Text = history[historyPos];
            input.CaretColumn = input.Text.Length;
            AcceptEvent();
        }
        else if (k.Keycode == Key.Down && history.Count > 0)
        {
            historyPos = Math.Min(history.Count, historyPos + 1);
            input.Text = historyPos < history.Count ? history[historyPos] : "";
            input.CaretColumn = input.Text.Length;
            AcceptEvent();
        }
        else if (k.Keycode is Key.Quoteleft or Key.Escape)
        {
            Toggle();
            AcceptEvent();
        }
    }

    void Print(string text) => output.AddText(text + "\n");

    /// <summary>Runs a command as if typed (used by automated runs).</summary>
    public void RunCommand(string line) => Submit(line);

    void Submit(string line)
    {
        input.Clear();
        line = line.Trim();
        if (line.Length == 0) return;
        history.Add(line);
        historyPos = history.Count;
        Print("> " + line);
        try { Print(Run(line)); }
        catch (Exception e) { Print("Error: " + e.Message); }
        Main.I.Hud.MarkDirty();
        Main.I.Map.MarkDirty();
    }

    string Run(string line)
    {
        var main = Main.I;
        var sim = main.Sim;
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string Arg(int i, string def = "") => parts.Length > i ? parts[i] : def;
        int Country(int i)
        {
            if (parts.Length <= i) return main.Player >= 0 ? main.Player : throw new ArgumentException("no country given and not playing one");
            var c = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(parts[i], StringComparison.OrdinalIgnoreCase)
                                                            || x.Name.Equals(parts[i], StringComparison.OrdinalIgnoreCase));
            return c?.Id ?? throw new ArgumentException($"no country '{parts[i]}'");
        }
        int Province(int i)
        {
            var key = string.Join(' ', parts.Skip(i));
            if (int.TryParse(key, out int id) && id >= 0 && id < sim.Map.Count) return id;
            var p = sim.Map.Provinces.FirstOrDefault(x => x.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
            return p?.Id ?? throw new ArgumentException($"no province '{key}'");
        }

        switch (parts[0].ToLowerInvariant())
        {
            case "help":
                return string.Join("\n", Commands.Select(c => $"{c.Name} {c.Args}".PadRight(24) + c.Help));
            case "tick":
            {
                int n = int.Parse(Arg(1, "1"), CultureInfo.InvariantCulture);
                var t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int i = 0; i < n; i++) sim.Tick();
                return $"Advanced {n} days to {sim.Date} in {System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds:F0} ms.";
            }
            case "money":
            {
                double amount = double.Parse(Arg(1, "0"), CultureInfo.InvariantCulture);
                if (!double.IsFinite(amount)) throw new ArgumentException($"'{Arg(1)}' is not a finite amount");
                int c = Country(2);
                sim.C(c).Treasury += amount;
                return $"{sim.CountryName(c)} now has {sim.C(c).Treasury:F0} gold.";
            }
            case "own":
            {
                // "own <province...> [tag]": the last word is a tag if it names a country.
                int c = main.Player;
                var last = parts[^1];
                var asCountry = sim.State.Countries.FirstOrDefault(x => x.Tag.Equals(last, StringComparison.OrdinalIgnoreCase));
                if (asCountry != null && parts.Length > 2) { c = asCountry.Id; parts = parts[..^1]; }
                if (c < 0) throw new ArgumentException("no country given and not playing one");
                int p = Province(1);
                sim.SetOwner(p, c);
                sim.SetController(p, c);
                return $"{sim.ProvinceName(p)} now belongs to {sim.CountryName(c)}.";
            }
            case "observe":
                main.Observe();
                return "Observing.";
            case "play":
            {
                int c = Country(1);
                main.PlayAs(c);
                return $"Playing {sim.CountryName(c)}.";
            }
            case "find":
            {
                var q = string.Join(' ', parts.Skip(1));
                var sb = new StringBuilder();
                foreach (var c in sim.State.Countries.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(10))
                    sb.AppendLine($"country {c.Tag} {c.Name}{(c.Alive ? "" : " (gone)")}");
                foreach (var p in sim.Map.Provinces.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).Take(10))
                    sb.AppendLine($"province {p.Id} {p.Name} ({sim.CountryName(sim.State.Provinces[p.Id].Owner)})");
                return sb.Length == 0 ? "Nothing found." : sb.ToString().TrimEnd();
            }
            case "info":
            {
                int p = Province(1);
                var ps = sim.State.Provinces[p];
                var sb = new StringBuilder();
                sb.AppendLine($"{p} {sim.ProvinceName(p)}: owner {sim.CountryName(ps.Owner)}, controller {sim.CountryName(ps.Controller)}");
                foreach (var g in ps.Pops)
                    sb.AppendLine($"  {sim.Data.PopClasses[g.Class].Name}, {sim.Data.Cultures[g.Culture].Name}, {sim.Data.Religions[g.Religion].Name}: {g.Size:F2}k, satisfaction {g.Satisfaction:P0}");
                sb.Append($"  buildings: {(ps.Buildings.Count == 0 ? "none" : string.Join(", ", ps.Buildings))}");
                return sb.ToString();
            }
            case "hash":
                return global::Sim.SaveGame.StateHash(sim.State);
            case "events":
            {
                var byKind = sim.State.Events.Heap.GroupBy(e => e.Kind).OrderBy(g => g.Key);
                var lines = byKind.Select(g => $"{g.Key}: {g.Count()} (next on day {g.Min(e => e.Day)})").ToList();
                return lines.Count == 0 ? "No pending events." : string.Join("\n", lines);
            }
            case "speed":
                main.Speed = Math.Clamp(int.Parse(Arg(1, "3"), CultureInfo.InvariantCulture), 1, 5);
                return $"Speed {main.Speed}.";
            case "lords":
            {
                int c = Country(1);
                var sb = new StringBuilder($"{sim.CountryName(c)} ({sim.RealmType(c).Name}), domain {sim.DomainShare(c):P0}:");
                foreach (int id in sim.LordsOf(c))
                {
                    var l = sim.State.Realm.Lords[id];
                    sb.Append($"\n  {id} {sim.LordName(l)}: {sim.HoldingsOf(id).Count} lands, loyalty {l.Loyalty:F0}, pays {l.Compliance:P0}, {sim.LordStrength(id):F0} men");
                }
                return sb.ToString();
            }
            case "revolt":
            {
                int id = int.Parse(Arg(1, "-1"), CultureInfo.InvariantCulture);
                int rebel = sim.StartRevolt(id);
                main.Map.MarkDirty();
                return rebel < 0 ? $"Lord {id} cannot rise (no such lord, or its head is not an adult)." : $"{sim.CountryName(rebel)} has risen.";
            }
            case "clear":
                output.Clear();
                return "";
            default:
                return $"Unknown command '{parts[0]}'. Type help.";
        }
    }
}
