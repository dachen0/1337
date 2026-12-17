using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Knowledge by field, languages and places, gained and lost yearly on the birthday from the career record
/// (persons.md §2.3):
/// ΔL = r·(1 + λ·a)·u·max(0, D − L) − δ·(1 − u)·max(0, L − F·L_peak), r = 1/τ, F = min(F_max, F_0 + 0.03·Y),
/// with u the share of the past year spent using the field (from the spells that overlap it), and D the depth of the
/// practice where the year was spent: know-how's depth there (1 with know-how off, §2.2's fallback).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>The depth of a field's practice where a person spends the year: know-how's depth at the place
    /// (<see cref="KnowledgeDepthAt"/>, TechniqueAccess.cs: war is drill; law administration or letters; accounts credit
    /// or administration; letters letters). 1 with know-how off or where no practice stands behind a field (§2.2).</summary>
    double PracticeDepth(int field, int province) => KnowledgeDepthAt(province, KnowledgeField.Ids[field]);

    /// <summary>Use of each field a spell gives in a full year (persons.uses), for this person.</summary>
    public double[] SpellUse(Character c, Spell s)
    {
        string id = s.Kind switch
        {
            SpellKind.Reign => "reign",
            SpellKind.Regency => "regency",
            SpellKind.Office => OfficeUseId(s.Ref),
            SpellKind.Command => "command",
            SpellKind.Campaign => "campaign",
            SpellKind.Lordship => "lordship",
            SpellKind.Church => "church",
            SpellKind.Upbringing => s.Variant switch { RaisedAtCourt => "upbringing_court", RaisedInHousehold => "upbringing_household", _ => "upbringing_home" },
            _ => "",
        };
        var u = PR.Use(id);
        if (s.Kind == SpellKind.Upbringing && c.Female && PR.Upbringing.GirlsNoWar && u[KnowledgeField.War] > 0)
        {
            // The girls' copy is made once per mix (the mixes are read only, as PR.Use's own arrays are).
            if (!girlsUse.TryGetValue(u, out var g))
            {
                g = (double[])u.Clone();
                g[KnowledgeField.War] = 0;
                girlsUse[u] = g;
            }
            u = g;
        }
        return u;
    }

    readonly Dictionary<double[], double[]> girlsUse = new(ReferenceEqualityComparer.Instance);
    string[] officeUseIds = Array.Empty<string>();

    /// <summary>"office_chancellor" and the like (persons.uses), made once per office.</summary>
    string OfficeUseId(int office)
    {
        if (office < 0) return "office_" + ((Office)office).ToString().ToLowerInvariant();
        if (office >= officeUseIds.Length) Array.Resize(ref officeUseIds, office + 1);
        return officeUseIds[office] ??= "office_" + ((Office)office).ToString().ToLowerInvariant();
    }

    /// <summary>Days of a spell that fall in [from, to), and for a reign only those after majority (a minor learns as a child).</summary>
    int Overlap(Character c, Spell s, int from, int to)
    {
        int start = Math.Max(from, s.Start), end = Math.Min(to, s.IsOpen ? to : s.End);
        if (s.Kind == SpellKind.Reign) start = Math.Max(start, c.Birth + CR.MajorityAge * 365);
        return Math.Max(0, end - start);
    }

    /// <summary>The use of each field over [from, to) as a share of that span (0..1 per field).</summary>
    public double[] UseOver(Character c, PersonRecord r, int from, int to)
    {
        var u = new double[KnowledgeField.Count];
        int span = to - from;
        if (span <= 0) return u;
        foreach (var s in r.Career)
        {
            int d = Overlap(c, s, from, to);
            if (d <= 0) continue;
            var mix = SpellUse(c, s);
            for (int f = 0; f < u.Length; f++) u[f] += mix[f] * d / span;
        }
        // u is a share of one year (§2.3): a field is used at most all year, and a man who holds three offices at once
        // spends a third of his year on each [chosen: the shares of a year sum to at most 1].
        double total = 0;
        for (int f = 0; f < u.Length; f++) total += u[f] = Math.Min(1, u[f]);
        if (total > 1) for (int f = 0; f < u.Length; f++) u[f] /= total;
        return u;
    }

    /// <summary>
    /// One step of §2.3 over <paramref name="t"/> years: ΔL = r(1+λa)·u·max(0, D − L) − δ(1 − u)·max(0, L − F·peak), with
    /// r = 1/τ, F = min(F_max, F_0 + F_y·Y) and <paramref name="learn"/> = 1 + λa; never above the deeper of D and L.
    /// </summary>
    public static double Step(FieldRules fr, double L, double peak, double years, double u, double learn, double D, double t)
    {
        double floor = Math.Min(fr.FloorMax, fr.FloorBase + fr.FloorPerYear * years);
        double gain = learn * u / fr.Tau * Math.Max(0, D - L);
        double loss = fr.Forget * (1 - u) * Math.Max(0, L - floor * peak);
        return Math.Clamp(L + t * (gain - loss), 0, Math.Max(D, L));
    }

    /// <summary>A year (or the part since the record was last updated) of learning and forgetting.</summary>
    void LearnYear(Character c, PersonRecord r)
    {
        int to = State.Day;
        int from = r.Updated < 0 ? to : Math.Max(r.Updated, to - 365);
        r.Updated = to;
        int span = to - from;
        if (span <= 0) return;
        double t = span / 365.0;
        var ap = PR.Aptitude;
        double learn = 1 + ap.Learning * Math.Clamp(AptitudeOf(r), -ap.Clamp, ap.Clamp);
        int home = ResidenceProvince(c);
        var u = UseOver(c, r, from, to);
        for (int f = 0; f < KnowledgeField.Count; f++)
        {
            double L = Step(PR.FieldList[f], LevelOf(r, f), r.Peak[f] / 10000.0, YearsOf(r, f), u[f], learn, PracticeDepth(f, home), t);
            r.Level[f] = (int)Math.Round(L * 10000);
            r.Peak[f] = Math.Max(r.Peak[f], r.Level[f]);
            r.Years[f] += (int)Math.Round(t * u[f] * 1000);
        }
        LearnLanguages(c, r, from, to, t, learn);
        LearnPlaces(c, r, from, to, t);
    }

    /// <summary>
    /// Languages (§2.1, §2.3): the mother tongue never fades; the court's tongue and the local tongue are learned by living
    /// among their speakers (τ = 4 years), the learned tongue of the religion by the Church and the chancery; any other
    /// fades as a field does.
    /// </summary>
    void LearnLanguages(Character c, PersonRecord r, int from, int to, double t, double learn)
    {
        var lr = PR.Languages;
        int span = to - from;
        var use = new SortedDictionary<int, double>();
        void Use(int lang, double share)
        {
            if (lang == int.MinValue || share <= 0) return;
            use[lang] = Math.Min(1, Math.Max(use.GetValueOrDefault(lang), share));
        }
        foreach (var s in r.Career)
        {
            int d = Overlap(c, s, from, to);
            if (d <= 0) continue;
            double share = (double)d / span;
            if (s.Kind == SpellKind.Residence)
            {
                if (s.Realm >= 0 && s.Realm < State.Countries.Count) Use(State.Countries[s.Realm].PrimaryCulture, share);
                Use(MajorCulture(s.Ref), share);
            }
            else if (s.Kind is SpellKind.Church || (s.Kind == SpellKind.Office && s.Ref == (int)Office.Chancellor))
                Use(-1 - c.Religion, share * SpellUse(c, s)[KnowledgeField.Letters]);
        }
        foreach (var (lang, u) in use)
            if (u > 0 && r.Languages.FindIndex(x => x.Language == lang) < 0) r.Languages.Add(new LanguageLevel { Language = lang });
        for (int i = 0; i < r.Languages.Count; i++)
        {
            var x = r.Languages[i];
            if (x.Mother) continue;
            double u = use.GetValueOrDefault(x.Language);
            double L = x.Level / 10000.0, peak = x.Peak / 10000.0;
            double floor = Math.Min(lr.FloorMax, lr.FloorBase + lr.FloorPerYear * x.Years / 1000.0);
            double gain = learn * u / lr.Tau * (1 - L);
            double loss = lr.Forget * (1 - u) * Math.Max(0, L - floor * peak);
            x.Level = (int)Math.Round(Math.Clamp(L + t * (gain - loss), 0, 1) * 10000);
            x.Peak = Math.Max(x.Peak, x.Level);
            x.Years += (int)Math.Round(t * u * 1000);
            r.Languages[i] = x;
        }
        r.Languages.RemoveAll(x => !x.Mother && x.Level <= 0);
        if (r.Languages.Count > lr.Max)
        {
            // Keep the mother tongue, then the strongest (the lower id on a tie).
            r.Languages.Sort((a, b) => a.Mother != b.Mother ? (a.Mother ? -1 : 1) : a.Level != b.Level ? b.Level.CompareTo(a.Level) : a.Language.CompareTo(b.Language));
            r.Languages.RemoveRange(lr.Max, r.Languages.Count - lr.Max);
        }
    }

    /// <summary>The culture of the largest people of a province (its tongue), or int.MinValue.</summary>
    int MajorCulture(int province)
    {
        if (province < 0 || province >= State.Provinces.Length) return int.MinValue;
        int best = int.MinValue;
        double size = 0;
        foreach (var g in State.Provinces[province].Pops)
            if (g.Size > size) { size = g.Size; best = g.Culture; }
        return best;
    }

    /// <summary>
    /// Places (§2.3): +0.2 a year resident or governing, +0.1 a campaign season (each region campaigned or fought in), −0.05
    /// a year absent down to a floor of 0.3 of the peak; the strongest six are kept.
    /// </summary>
    void LearnPlaces(Character c, PersonRecord r, int from, int to, double t)
    {
        var pr = PR.Places;
        int span = to - from;
        var gain = new SortedDictionary<int, double>();
        foreach (var s in r.Career)
        {
            if (s.Place < 0) continue;
            if (s.Kind is SpellKind.Battle or SpellKind.Siege)
            {
                if (s.Start >= from && s.Start < to) gain[s.Place] = Math.Max(gain.GetValueOrDefault(s.Place), pr.GainCampaign);
                continue;
            }
            int d = Overlap(c, s, from, to);
            if (d <= 0) continue;
            double g = s.Kind switch
            {
                SpellKind.Residence or SpellKind.Reign or SpellKind.Regency or SpellKind.Lordship => pr.GainResident * d / 365.0,
                SpellKind.Campaign => pr.GainCampaign,
                _ => 0,
            };
            if (g > 0) gain[s.Place] = Math.Max(gain.GetValueOrDefault(s.Place), g);
        }
        foreach (var (region, g) in gain)
            if (r.Places.FindIndex(x => x.Region == region) < 0) r.Places.Add(new PlaceLevel { Region = region });
        for (int i = 0; i < r.Places.Count; i++)
        {
            var x = r.Places[i];
            double L = x.Level / 10000.0;
            if (gain.TryGetValue(x.Region, out var g)) L = Math.Min(1, L + g);
            else L = Math.Max(pr.Floor * x.Peak / 10000.0, L - pr.LossAbsent * t);
            x.Level = (int)Math.Round(L * 10000);
            x.Peak = Math.Max(x.Peak, x.Level);
            r.Places[i] = x;
        }
        r.Places.RemoveAll(x => x.Level <= 0);
        r.Places.Sort((a, b) => a.Level != b.Level ? b.Level.CompareTo(a.Level) : a.Region.CompareTo(b.Region));
        if (r.Places.Count > pr.Max) r.Places.RemoveRange(pr.Max, r.Places.Count - pr.Max);
    }

    // ------------------------------------------------------------------ reading (the panel, the CLI report)

    /// <summary>"knows accounts well": a band, never the number (§4). [chosen] bands on the level.</summary>
    /// <summary>A field's level as words for the panel (§4: a band, never the number) [chosen bands: 0.1, 0.3, 0.55, 0.8; 0.6
    /// is the design's working command, so "well" begins a little above it].</summary>
    public static string KnowledgeBand(string field, double level) => level switch
    {
        < 0.1 => $"Knows nothing of {field}",
        < 0.3 => $"Knows a little of {field}",
        < 0.55 => $"Knows something of {field}",
        < 0.8 => $"Knows {field} well",
        _ => $"A master of {field}",
    };

    /// <summary>A spoken tongue's level as words [chosen bands].</summary>
    public static string LanguageBand(double level) => level switch
    {
        >= 0.999 => "mother tongue",
        >= 0.8 => "fluent",
        >= 0.5 => "speaks it",
        _ => "a few words",
    };

    /// <summary>The spells that gave a field, newest first, with the years of use each gave (the record knowledge comes from).</summary>
    public List<(Spell Spell, double Years)> FieldSources(Character c, PersonRecord r, int field)
    {
        var list = new List<(Spell, double)>();
        for (int i = r.Career.Count - 1; i >= 0; i--)
        {
            var s = r.Career[i];
            double u = SpellUse(c, s)[field];
            if (u <= 0) continue;
            int end = s.IsOpen ? State.Day : s.End;
            int start = s.Kind == SpellKind.Reign ? Math.Max(s.Start, c.Birth + CR.MajorityAge * 365) : s.Start;
            double years = Math.Max(0, end - start) / 365.0 * u;
            if (years > 0) list.Add((s, years));
        }
        return list;
    }

    /// <summary>"Treasurer of Arland 1351–1358 (won)": a spell for the panel.</summary>
    public string DescribeSpell(Spell s, int who = -1)
    {
        string realm = s.Realm >= 0 && s.Realm < State.Countries.Count ? State.Countries[s.Realm].Name : "";
        string what = s.Kind switch
        {
            SpellKind.Upbringing => s.Variant switch
            {
                RaisedAtCourt when s.Ref == who && who >= 0 => $"Raised at his own court, a ruler under age{(realm != "" ? $" ({realm})" : "")}",
                RaisedAtCourt => $"Raised at the court of {(Ch(s.Ref) is { } h ? NameOf(h) : "the ruler")}{(realm != "" ? $" ({realm})" : "")}",
                RaisedInHousehold => $"Raised in the household of {(Ch(s.Ref) is { } h2 ? $"{NameOf(h2)} of House {HouseName(h2.House)}" : "a lord")}",
                _ => $"Raised at home by {(Ch(s.Ref) is { } h3 ? NameOf(h3) : "kin")}",
            },
            SpellKind.Residence => $"Lived at {(s.Ref >= 0 && s.Ref < Map.Count ? ProvinceName(s.Ref) : "?")}{(realm != "" ? $" ({realm})" : "")}",
            SpellKind.Reign => $"Ruler of {realm}",
            SpellKind.Regency => $"Regent of {realm}",
            SpellKind.Office => $"{Capitalise(OfficeName((Office)s.Ref))} of {realm}",
            SpellKind.Command => $"Commanded an army of {realm}",
            SpellKind.Campaign => $"On campaign for {realm} from {RegionName(s.Place)}",
            SpellKind.Battle => $"Battle in {RegionName(s.Place)}",
            SpellKind.Siege => $"Siege of {(s.Ref >= 0 && s.Ref < Map.Count ? ProvinceName(s.Ref) : "?")}",
            SpellKind.Lordship => $"Held the lands of {(LordById(s.Ref) is { } l ? LordName(l) : "a lordship")}",
            SpellKind.Church => "In the Church",
            _ => s.Kind.ToString(),
        };
        int y0 = new Date(s.Start).Year;
        string when = s.Kind is SpellKind.Battle or SpellKind.Siege ? $"{y0}" : s.IsOpen ? $"since {y0}" : $"{y0}–{new Date(s.End).Year}";
        string how = s.How switch
        {
            SpellEnd.Won => s.Kind == SpellKind.Siege ? ", taken" : ", won",
            SpellEnd.Lost => ", lost",
            SpellEnd.Died => ", until death",
            SpellEnd.Deposed => ", lost the throne",
            _ => "",
        };
        return $"{what}, {when}{how}";
    }

    static string Capitalise(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>A language's name: a culture's tongue, or the learned tongue of a religion.</summary>
    public string LanguageName(int lang)
    {
        if (lang >= 0) return lang < Data.Cultures.Count ? Data.Cultures[lang].Name : $"tongue {lang}";
        int religion = -1 - lang;
        return religion < Data.Religions.Count ? $"the learned tongue of the {Data.Religions[religion].Name}" : "a learned tongue";
    }
}
