using Godot;
using Sim;

namespace Game;

/// <summary>
/// The registered sections of one host and tab, for one province, country or army, in a column. Each section is
/// rebuilt only when its signature changes, so the others keep their tooltips open while time runs; a section that
/// fails shows its error instead of breaking the panel.
/// </summary>
public partial class SectionView : VBoxContainer
{
    sealed class Entry
    {
        public VBoxContainer? Column;
        public long Sig;
        public bool Built;
    }

    readonly SectionHost host;
    readonly string view;
    readonly Func<SectionContext, long> defaultSignature;
    readonly Dictionary<string, Entry> entries = new();
    int id = -1, player = -2;
    string tab = "";
    bool sea;

    /// <param name="defaultSignature">Signature of sections that give none: what the host's sections usually read.</param>
    /// <param name="view">For <see cref="SectionHost.View"/>: the view's id (<see cref="SectionSpec.View"/>).</param>
    public SectionView(SectionHost host, Func<SectionContext, long> defaultSignature, string view = "")
    {
        this.host = host;
        this.view = view;
        this.defaultSignature = defaultSignature;
        AddThemeConstantOverride("separation", 5);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    public SectionView() : this(SectionHost.Province, _ => 0) { }

    /// <summary>The sections that would show for this subject and tab (by their Visible test, before building).</summary>
    public static IEnumerable<SectionSpec> Candidates(SectionHost host, string? tab, SectionContext x, string view = "")
    {
        bool sea = host == SectionHost.Province && x.Sea;
        foreach (var s in UiRegistry.I.SectionsOf(host, tab, view))
        {
            if (host == SectionHost.Province && (sea ? !s.OnSea : !s.OnLand)) continue;
            bool visible;
            try { visible = s.Visible?.Invoke(x) ?? true; }
            catch (Exception e) { GD.PushError($"Section {s.Host}/{s.Id} Visible failed: {e.Message}"); visible = false; }
            if (visible) yield return s;
        }
    }

    /// <summary>Shows a subject's tab: rebuilds everything when the subject, player or tab changed, else only changed sections.</summary>
    public void Show(Simulation sim, int subject, int pov, string? tabName)
    {
        var x = new SectionContext(sim, subject, pov);
        bool isSea = host == SectionHost.Province && x.Sea;
        string t = tabName ?? "";
        if (subject != id || pov != player || t != tab || isSea != sea)
        {
            id = subject; player = pov; tab = t; sea = isSea;
            Clear();
        }
        var specs = Candidates(host, tabName, x, view).ToList();
        bool structural = entries.Count != specs.Count || specs.Any(s => !entries.ContainsKey(s.Id));
        if (structural)
            foreach (var key in entries.Keys.Where(k => specs.All(s => s.Id != k)).ToList())
            {
                entries[key].Column?.QueueFree();
                entries.Remove(key);
            }
        foreach (var s in specs)
        {
            long sig;
            try { sig = s.Signature?.Invoke(x) ?? defaultSignature(x); }
            catch (Exception) { sig = long.MinValue; }
            if (!entries.TryGetValue(s.Id, out var e)) entries[s.Id] = e = new Entry();
            if (e.Built && e.Sig == sig) continue;
            e.Built = true;
            e.Sig = sig;
            var col = SectionBuilder.Build(s, x);
            if (e.Column != null && col != null && !structural && e.Column.GetParent() == this)
            {
                // Replace in place: the other sections stay as they are.
                int at = e.Column.GetIndex();
                RemoveChild(e.Column);
                e.Column.QueueFree();
                AddChild(col);
                MoveChild(col, at);
                e.Column = col;
                continue;
            }
            if ((e.Column == null) != (col == null)) structural = true;
            if (e.Column != null) { if (e.Column.GetParent() == this) RemoveChild(e.Column); e.Column.QueueFree(); }
            e.Column = col;
        }
        if (!structural) return;
        // Lay the columns out again, with rules between them.
        var columns = new HashSet<Node>(entries.Values.Where(e => e.Column != null).Select(e => (Node)e.Column!));
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            if (!columns.Contains(c)) c.QueueFree(); // rules and the "nothing" line
        }
        bool first = true;
        foreach (var s in specs)
        {
            var col = entries[s.Id].Column;
            if (col == null) continue;
            if (!first && s.Separator) AddChild(new HSeparator());
            AddChild(col);
            first = false;
        }
        if (first) AddChild(Ui.Text("Nothing to show here.", 13, Ui.Dim));
    }

    /// <summary>Forgets everything built, so the next Show rebuilds all.</summary>
    public void Clear()
    {
        foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); }
        foreach (var e in entries.Values) e.Column?.QueueFree();
        entries.Clear();
    }
}
