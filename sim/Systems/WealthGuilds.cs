using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Wealth W3 part 2 (docs/design/wealth.md §5, §22; data wealth_guilds, guild_customs, with wealth_bands): bodies of
/// masters in the market towns of regions whose customs have them, where the town's burghers are at least
/// guild_min_burghers thousand. Each January, in a guild town: those who came into the burgher class since last year
/// (migrants, the growth of the town) come in as journeymen and wage-workers (band 3), not as masters; a share of the
/// masters' places falls vacant (one in guild_career_years), masters' sons take guild_kin_share of them at the kin's fee,
/// and journeymen who have served their term take the rest, and any place the town's trade supports beyond its masters
/// (the opening share of masters), as far as the journeymen's coin pays the entry fee (entry_fee_years of a wage-worker's
/// income; no more than guild_fee_coin_share of their coin a year) to the guild's chest. Members pay dues to the chest; the chest pays aid to the masters' band (widows, the sick, burials). A
/// year in which the town's burghers fall by guild_plague_loss is a plague: a council the guild does not hold cuts the
/// fee for guild_relief_years (Epstein: entry rules lifted after epidemics); where the guild holds the council it stays.
/// Towns without a guild keep W1's shares (any journeyman who has served may set up). No goods or coin are made: fees,
/// dues and aid move through the ledger (causes GuildFee, GuildDues, GuildAid).
/// </summary>
public partial class Simulation
{
    /// <summary>Wealth W3 part 2 on: the bands and wealth_guilds.</summary>
    public bool GuildsOn => WealthOn && D.WealthGuilds;

    List<GuildState>? GuildList => State.Money?.Wealth?.Guilds;

    /// <summary>The guilds opened (0 before they open or with guilds off); kept by the ledger with their towns.</summary>
    public int GuildCount => State.Money?.Ledger?.GuildTown?.Length ?? 0;

    /// <summary>A guild's town, or -1: the ledger's copy, so that pricing a chest reads no wealth state.</summary>
    public int GuildTown(int id) => State.Money?.Ledger?.GuildTown is { } t && id >= 0 && id < t.Length ? t[id] : -1;

    /// <summary>The guild of a town, or -1 (the guilds are kept in the order of their towns).</summary>
    public int GuildOfTown(int p) => State.Money?.Ledger?.GuildTown is { } t && Array.BinarySearch(t, p) is >= 0 and var i ? i : -1;

    /// <summary>A journeyman's entry fee in a guild's town now, gold at 1337 prices a head (eased after a plague where the council cut it).</summary>
    public double GuildFeeAHead(int id) => GuildAt(id) is null ? 0 : GuildFee(id) / 1000;

    public GuildState? GuildAt(int id) => GuildList is { } l && id >= 0 && id < l.Count ? l[id] : null;

    /// <summary>A guild's chest in gold at 1337 prices.</summary>
    public double GuildChest(int id) => CoinValue(Holder.Guild(id)) / Math.Max(1e-12, HolderLevel(Holder.Guild(id)));

    /// <summary>The custom of bodies of masters at a province (null: none in its region's data).</summary>
    public GuildCustom? GuildCustomAt(int p)
    {
        bool coords = Map.HasCoordinates && p >= 0 && p < Map.Count && Map.Provinces[p].Lat is not null && Map.Provinces[p].Lon is not null;
        foreach (var c in D.GuildCustoms)
        {
            if (c.Lat == null || c.Lon == null) return c; // everywhere
            if (!coords) continue;
            double la = Map.Provinces[p].Lat!.Value, lo = Map.Provinces[p].Lon!.Value;
            if (la >= c.Lat[0] && la <= c.Lat[1] && lo >= c.Lon[0] && lo <= c.Lon[1]) return c;
        }
        return null;
    }

    /// <summary>Thousands of burghers (bands 3-5) in a province.</summary>
    double BurgherPeople(int p) => BandPeople(p, 3) + BandPeople(p, 4) + BandPeople(p, 5);

    /// <summary>
    /// Whether the guilds hold a town's council: a draw against the custom's council_share, keyed by the guilds' seed (taken
    /// once from the game's stream without drawing from it, as the persons' is), the purpose and the town; made once, when
    /// the guilds open.
    /// </summary>
    static bool GuildHoldsCouncil(ulong seed, int town, double share)
    {
        var r = new Rng(seed ^ 0x6775696C645F636FUL ^ ((ulong)(town + 1) * 0x9E3779B97F4A7C15UL));
        return r.NextDouble() < share;
    }

    /// <summary>Once, with guilds on: a guild in each market town of a region with a custom and enough burghers.</summary>
    void OpenGuilds()
    {
        var w = WS;
        if (w.Guilds != null) return;
        var list = new List<GuildState>();
        w.GuildSeed = new Rng(State.Rng.State ^ 0x6775696C64UL).NextU64();
        var mm = MoneyS;
        for (int m = 0; m < mm.Markets.Count; m++)
        {
            int p = mm.Markets[m].Town;
            if (p < 0 || Map.Provinces[p].Sea || GuildCustomAt(p) is not { } c) continue;
            double size = BurgherPeople(p);
            if (size < D.GuildMinBurghers) continue;
            list.Add(new GuildState { Town = p, Custom = D.GuildCustoms.IndexOf(c), Council = GuildHoldsCouncil(w.GuildSeed, p, c.CouncilShare), LastSize = size });
        }
        list.Sort((a, b) => a.Town.CompareTo(b.Town));
        w.Guilds = list;
        LG.Guild = new double[list.Count * 2];
        LG.GuildTown = list.Select(g => g.Town).ToArray();
    }

    /// <summary>The guilds' January (MonthlyWealth's hook, with guilds on).</summary>
    void GuildsMonth()
    {
        if (WS.Guilds == null) OpenGuilds();
        if (Date.Month != 1) return;
        for (int i = 0; i < WS.Guilds!.Count; i++) GuildYear(i);
    }

    /// <summary>A guild town's fee for a journeyman this year (gold at 1337 prices for a thousand people: a year's income of theirs).</summary>
    double GuildFee(int i)
    {
        var g = WS.Guilds![i];
        int p = g.Town;
        double people = BandPeople(p, 3);
        if (people <= 0) return 0;
        double fee = D.GuildCustoms[g.Custom].EntryFeeYears * 12 * BandGross(p, 3) / people;
        return g.Relief > 0 ? fee * D.GuildPlagueFeeCut : fee;
    }

    /// <summary>
    /// What a burgher band can pay the guild: its coin beyond a month's purchases (gold at 1337 prices). A band that holds
    /// less pays nothing, so a guild never takes the last coin of a town whose burghers hold little.
    /// </summary>
    double GuildPurse(int p, int b)
    {
        int m = MarketOf(p);
        if (m < 0) return 0;
        var h = Holder.Band(p, b);
        return Math.Max(0, CoinValue(h) / Math.Max(1e-12, HolderLevel(h)) - MuAt(m) * BandWant(p, b, wDiv, p * DL));
    }

    /// <summary>One guild's year: newcomers as journeymen, the plague and the council, places and entry, dues and aid.</summary>
    void GuildYear(int i)
    {
        var w = WS;
        var g = w.Guilds![i];
        int p = g.Town;
        var c = D.GuildCustoms[g.Custom];
        double size = BurgherPeople(p);
        if (size <= 0) { g.LastSize = 0; return; }
        int o = p * NB;
        // Newcomers since last year come in as journeymen and wage-workers; a fall in numbers takes all bands alike.
        if (g.LastSize > 0 && size > g.LastSize)
        {
            double keep = g.LastSize / size;
            w.People[o + 4] *= keep;
            w.People[o + 5] *= keep;
            w.People[o + 3] = 1 - w.People[o + 4] - w.People[o + 5];
        }
        // A plague year: the council decides on entry. A council the guild holds keeps the fee.
        if (g.LastSize > 0 && size < (1 - D.GuildPlagueLoss) * g.LastSize)
        {
            g.Plagues++;
            if (!g.Council) g.Relief = D.GuildReliefYears;
        }
        double fee = GuildFee(i);
        // Places: a share of the masters' fall vacant; sons take their share of them at the kin's fee. Beyond them, the places
        // the town's trade supports beyond its masters (W1's masters' share, where a town without a guild stays): newcomers
        // came in as journeymen and must serve the term first, so a term's share of that gap opens a year. While entry is
        // eased after a plague, the term is waived: the whole gap is open to every journeyman, at the cut fee.
        bool eased = g.Relief > 0;
        double s3 = w.People[o + 3], s4 = w.People[o + 4];
        double vacant = s4 / D.GuildCareerYears, sons = vacant * D.GuildKinShare;
        double gap = Math.Max(0, D.BandPeopleBurghers[1] - s4);
        double open = vacant - sons + (eased ? gap : gap / c.ApprenticeYears);
        // Journeymen who have served their term seek the open places. The fees are paid from the journeymen's coin (an
        // entrant's savings and what his kin and fellows lend him) beyond a month's purchases, at most guild_fee_coin_share
        // of it in a year: as many enter as that pays for.
        double served = eased ? s3 : s3 / c.ApprenticeYears;
        var band = Holder.Band(p, 3);
        double lv = Math.Max(1e-12, HolderLevel(band));
        double purse = D.GuildFeeCoinShare * GuildPurse(p, 3);
        double want = Math.Min(open, served), cost = want * size * fee;
        double entered = want;
        if (cost > 0)
        {
            double paid = MoveValue(band, Holder.Guild(i), MoneyCause.GuildFee, Math.Min(cost, purse) * lv) / lv;
            entered = want * Math.Min(1, paid / cost);
            g.Fees += paid;
        }
        // Sons take their fathers' places whatever they hold, paying the kin's fee as far as a master's purse a head goes.
        var masters = Holder.Band(p, 4);
        double lm = Math.Max(1e-12, HolderLevel(masters));
        double head4 = GuildPurse(p, 4) / Math.Max(1e-12, s4 * size);
        double sonsFee = sons * size * Math.Min(fee * c.FeeKinShare, head4);
        if (sonsFee > 0) g.Fees += MoveValue(masters, Holder.Guild(i), MoneyCause.GuildFee, sonsFee * lm) / lm;
        // The vacant places not taken by sons fall back to the journeymen; those who entered become masters.
        double fall = vacant - sons;
        w.People[o + 4] = Math.Clamp(s4 - fall + entered, 0, 1 - w.People[o + 5]);
        w.People[o + 3] = 1 - w.People[o + 4] - w.People[o + 5];
        g.Entered += entered * size;
        g.Sons += sons * size;
        g.Refused += Math.Max(0, served - entered) * size;
        // Dues to the chest, a share of the masters' income paid from their purse (a month's income at most each month,
        // so where masters hold less beyond a month's purchases, less), and aid from the chest.
        var mb = masters;
        double lb = lm;
        double dues = D.GuildDuesShare * 12 * Math.Min(BandGross(p, 4), GuildPurse(p, 4));
        if (dues > 0) g.Dues += MoveValue(mb, Holder.Guild(i), MoneyCause.GuildDues, dues * lb) / lb;
        double aid = D.GuildAidShare * GuildChest(i);
        var chest = Holder.Guild(i);
        double lc = Math.Max(1e-12, HolderLevel(chest));
        if (aid > 0) g.Aid += MoveValue(chest, mb, MoneyCause.GuildAid, aid * lc) / lc;
        if (g.Relief > 0) g.Relief--;
        g.LastSize = size;
    }

    /// <summary>The guilds' invariants: the burghers' shares in a guild town sum to one and none is negative; the ledger's towns match.</summary>
    void CheckGuilds(List<GuildState> l, Action<string> bad)
    {
        if (LG.GuildTown == null || LG.GuildTown.Length != l.Count || l.Where((g, i) => LG.GuildTown[i] != g.Town).Any()) bad("guilds: the ledger's towns differ from the guilds'");
        if (LG.Guild == null || LG.Guild.Length < l.Count * 2) bad($"guilds: {l.Count} guilds, the ledger keeps {LG.Guild?.Length / 2 ?? 0}");
        var w = WS;
        foreach (var g in l)
        {
            int o = g.Town * NB;
            double s3 = w.People[o + 3], s4 = w.People[o + 4], s5 = w.People[o + 5];
            if (s3 < -1e-9 || s4 < -1e-9 || s5 < -1e-9 || Math.Abs(s3 + s4 + s5 - 1) > 1e-9) bad($"guild at {g.Town}: burghers' shares {s3} {s4} {s5}");
            if (g.Custom < 0 || g.Custom >= D.GuildCustoms.Count) bad($"guild at {g.Town}: custom {g.Custom}");
        }
    }

    /// <summary>A master's income a head against a journeyman's in a guild's town (0 where either band is empty).</summary>
    public double GuildPremium(int id)
    {
        if (GuildAt(id) is not { } g) return 0;
        double p4 = BandPeople(g.Town, 4), p3 = BandPeople(g.Town, 3), g3 = BandGross(g.Town, 3);
        return p4 > 0 && p3 > 0 && g3 > 0 ? BandGross(g.Town, 4) / p4 / (g3 / p3) : 0;
    }

    /// <summary>Masters in guild towns against masters in all market towns (thousands each), for the reports.</summary>
    public (double Guild, double All) GuildMasters()
    {
        double inGuild = 0, all = 0;
        var towns = new HashSet<int>();
        if (GuildList is { } l) foreach (var g in l) towns.Add(g.Town);
        foreach (var mk in MoneyS.Markets)
        {
            int p = mk.Town;
            if (p < 0 || Map.Provinces[p].Sea) continue;
            double m = BandPeople(p, 4);
            all += m;
            if (towns.Contains(p)) inGuild += m;
        }
        return (inGuild, all);
    }
}
