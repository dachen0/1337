using Sim.State;

namespace Sim;

public sealed partial class Simulation
{
    /// <summary>
    /// Debugging aid for tests and long runs (never called by <see cref="Tick"/>): checks that the state is
    /// consistent. No NaN or negative pops, men, food or stores; finite money; armies in valid land provinces
    /// with living owners; valid owners and controllers; living rulers, regents and commanders; character,
    /// house and war references that resolve; wars whose sides are living, distinct countries; truces and
    /// alliances between distinct countries not at war; one overlord per subject; suspended wars apart from the
    /// wars being fought, with living, distinct sides and their leaders under a truce. Returns one line per problem (at most <paramref name="max"/>);
    /// an empty list means the state is sound.
    /// </summary>
    public List<string> CheckInvariants(int max = 50)
    {
        var problems = new List<string>();
        void Bad(string what) { if (problems.Count < max) problems.Add($"{Date}: {what}"); }
        static bool Ok(double v) => double.IsFinite(v) && v >= 0;
        var st = State;
        int nc = st.Countries.Count, np = st.Provinces.Length;
        bool Country(int c) => c >= 0 && c < nc;
        bool LivingCountry(int c) => Country(c) && st.Countries[c].Alive;
        bool Land(int p) => p >= 0 && p < np && !Map.Provinces[p].Sea;

        for (int p = 0; p < np; p++)
        {
            var ps = st.Provinces[p];
            string where = $"province {p} ({ProvinceName(p)})";
            foreach (var g in ps.Pops)
                if (!Ok(g.Size) || !double.IsFinite(g.Satisfaction)) Bad($"{where}: pop size {g.Size}, satisfaction {g.Satisfaction}");
            if (!Ok(ps.Food) || !Ok(ps.Stores) || !Ok(ps.Harvested) || !Ok(ps.NormalHarvest) || !double.IsFinite(ps.FoodTrade))
                Bad($"{where}: food {ps.Food}, stores {ps.Stores}, harvested {ps.Harvested}/{ps.NormalHarvest}, trade {ps.FoodTrade}");
            if (!Ok(ps.FoodPrice) || !Ok(ps.Ration) || !Ok(ps.Hunger) || !double.IsFinite(ps.HarvestFactor) || !double.IsFinite(ps.Weather))
                Bad($"{where}: price {ps.FoodPrice}, ration {ps.Ration}, hunger {ps.Hunger}, harvest {ps.HarvestFactor}, weather {ps.Weather}");
            if (!(ps.Devastation >= 0 && ps.Devastation <= 1)) Bad($"{where}: devastation {ps.Devastation}");
            if (!Ok(ps.SiegeProgress) || !Ok(ps.SiegeRequired)) Bad($"{where}: siege {ps.SiegeProgress}/{ps.SiegeRequired}");
            if (ps.Owner >= 0 && !LivingCountry(ps.Owner)) Bad($"{where}: owner {ps.Owner} is not a living country");
            if (ps.Controller >= 0 && !LivingCountry(ps.Controller)) Bad($"{where}: controller {ps.Controller} is not a living country");
            if (ps.Owner < 0 && !Map.Provinces[p].Sea && ps.Controller >= 0) Bad($"{where}: controlled by {ps.Controller} but owned by nobody");
            if (ps.Controller != ps.Owner && ps.Owner >= 0 && ps.Controller >= 0 && !AtWar(ps.Controller, ps.Owner))
                Bad($"{where}: occupied by {CountryName(ps.Controller)}, not at war with the owner {CountryName(ps.Owner)}");
            if (ps.SiegeBy >= 0 && !LivingCountry(ps.SiegeBy)) Bad($"{where}: besieged by {ps.SiegeBy}, not a living country");
        }

        foreach (var c in st.Countries)
        {
            string who = $"country {c.Id} ({c.Name})";
            if (!double.IsFinite(c.Treasury) || !Ok(c.Manpower) || !Ok(c.MaxManpower) || !Ok(c.Stragglers))
                Bad($"{who}: treasury {c.Treasury}, manpower {c.Manpower}/{c.MaxManpower}, stragglers {c.Stragglers}");
            if (!c.Alive) continue;
            if (ProvincesOf(c.Id).Count == 0) Bad($"{who}: alive with no provinces");
            // Crown finance: arrears never negative; loans finite; debt within the ceiling the monthly pass enforces.
            var f = c.Finance;
            if (!Ok(f.HouseholdArrears) || !Ok(f.PayArrears) || !Ok(f.MonthsUnpaid) || !Ok(f.PayMen) || !Ok(f.Revenue))
                Bad($"{who}: arrears {f.HouseholdArrears}/{f.PayArrears}, months unpaid {f.MonthsUnpaid}, pay men {f.PayMen}, revenue {f.Revenue}");
            foreach (var l in f.Loans)
                if (!Ok(l.Principal) || !Ok(l.Rate)) Bad($"{who}: loan {l.Id} principal {l.Principal}, rate {l.Rate}");
            double debt = TotalDebt(c.Id), ceiling = DebtCeiling(c.Id);
            if (debt > ceiling * 1.0001 + 1) Bad($"{who}: debt {debt:F1} above its ceiling {ceiling:F1}");
            if (c.Capital < 0 || c.Capital >= np || st.Provinces[c.Capital].Owner != c.Id) Bad($"{who}: capital {c.Capital} is not its own province");
            var ruler = Ch(c.Ruler);
            if (ruler == null || !ruler.Alive) Bad($"{who}: ruler {c.Ruler} is dead or missing");
            if (c.Regent >= 0)
            {
                var g = Ch(c.Regent);
                if (g == null || !g.Alive) Bad($"{who}: regent {c.Regent} is dead or missing");
                else if (g.Country != c.Id || RealmRuledBy(g.Id) >= 0) Bad($"{who}: regent {NameOf(g)} lives in {CountryName(g.Country)} or rules another realm");
            }
            if (c.Minority && ruler != null && IsAdult(ruler)) Bad($"{who}: minority for an adult ruler");
        }

        var armyIds = new HashSet<int>();
        foreach (var a in st.Armies)
        {
            string what = $"army {a.Id} ({a.Name} of {(Country(a.Owner) ? CountryName(a.Owner) : a.Owner.ToString())})";
            if (!armyIds.Add(a.Id)) Bad($"{what}: duplicate id");
            if (!LivingCountry(a.Owner)) Bad($"{what}: owner is not a living country");
            if (!Land(a.Location)) Bad($"{what}: location {a.Location} is not a land province");
            if (!Ok(a.Men) || !Ok(a.Morale) || !double.IsFinite(a.MoveProgress)) Bad($"{what}: men {a.Men}, morale {a.Morale}, progress {a.MoveProgress}");
            if (a.Regiments < 1) Bad($"{what}: {a.Regiments} regiments");
            foreach (int p in a.Path) if (!Land(p)) { Bad($"{what}: path through {p}, not a land province"); break; }
            if (a.Commander >= 0 && Ch(a.Commander) is not { Alive: true }) Bad($"{what}: commander {a.Commander} is dead or missing");
        }

        var warIds = new HashSet<int>();
        foreach (var w in st.Wars)
        {
            string what = $"war {w.Id} ({w.Name})";
            if (!warIds.Add(w.Id)) Bad($"{what}: duplicate id");
            if (w.Attackers.Count == 0 || w.Defenders.Count == 0) Bad($"{what}: a side is empty ({w.Attackers.Count} attackers, {w.Defenders.Count} defenders)");
            var seen = new HashSet<int>();
            foreach (int c in w.Attackers.Concat(w.Defenders))
            {
                if (!LivingCountry(c)) Bad($"{what}: participant {c} is not a living country");
                if (!seen.Add(c)) Bad($"{what}: {(Country(c) ? CountryName(c) : c.ToString())} takes part twice (or fights itself)");
            }
            if (!double.IsFinite(w.BattleScore) || !double.IsFinite(w.AimScore)) Bad($"{what}: battle score {w.BattleScore}, aim score {w.AimScore}");
            foreach (int p in w.AimProvinces) if (!Land(p)) { Bad($"{what}: aim province {p} is not land"); break; }
        }
        foreach (var w in st.Wars)
            if (w.Suspended) Bad($"war {w.Id} ({w.Name}) is fought but has a truce until {w.TruceUntil}");
        var dip0 = st.Diplomacy;
        for (int i = 0; i < dip0.Suspended.Count; i++)
        {
            var w = dip0.Suspended[i];
            string what = $"suspended war {w.Id} ({w.Name})";
            if (i > 0 && dip0.Suspended[i - 1].Id >= w.Id) Bad($"{what}: suspended wars not sorted by id");
            if (!warIds.Add(w.Id)) Bad($"{what}: also among the wars being fought, or listed twice");
            if (!w.Suspended) Bad($"{what}: no truce date");
            if (IsRising(w)) Bad($"{what}: a rising for redress or independence may not be suspended by a truce (a war for the throne may)");
            if (w.Attackers.Count == 0 || w.Defenders.Count == 0) Bad($"{what}: a side is empty");
            var seen = new HashSet<int>();
            foreach (int c in w.Attackers.Concat(w.Defenders))
            {
                if (!LivingCountry(c)) Bad($"{what}: participant {c} is not a living country");
                if (!seen.Add(c)) Bad($"{what}: {(Country(c) ? CountryName(c) : c.ToString())} takes part twice");
            }
            if (w.Suspended && w.TruceUntil > st.Day && w.Attacker >= 0 && w.Defender >= 0 && TruceBetween(w.Attacker, w.Defender) == null && !AtWar(w.Attacker, w.Defender))
                Bad($"{what}: its leaders hold no truce");
            if (!double.IsFinite(w.BattleScore) || !double.IsFinite(w.AimScore)) Bad($"{what}: battle score {w.BattleScore}, aim score {w.AimScore}");
        }
        foreach (var t in st.Truces)
            if (!Country(t.A) || !Country(t.B) || t.A == t.B) Bad($"truce between {t.A} and {t.B}");
            else if (AtWar(t.A, t.B)) Bad($"truce between {CountryName(t.A)} and {CountryName(t.B)}, who are at war");
            else if (t.WarId >= 0 && !dip0.Suspended.Any(w => w.Id == t.WarId)) Bad($"truce between {CountryName(t.A)} and {CountryName(t.B)} belongs to war {t.WarId}, which is not suspended");
        foreach (var p in dip0.Proposals)
            if (!Country(p.From) || !Country(p.To) || p.From == p.To) Bad($"proposal {p.Id} from {p.From} to {p.To}");
        var dip = st.Diplomacy;
        foreach (var al in dip.Alliances)
        {
            if (!LivingCountry(al.A) || !LivingCountry(al.B) || al.A >= al.B) Bad($"alliance between {al.A} and {al.B}");
            else if (AtWar(al.A, al.B)) Bad($"allies {CountryName(al.A)} and {CountryName(al.B)} are at war");
        }
        for (int i = 0; i < dip.Alliances.Count; i++)
            for (int j = i + 1; j < dip.Alliances.Count; j++)
                if (dip.Alliances[i].A == dip.Alliances[j].A && dip.Alliances[i].B == dip.Alliances[j].B) Bad($"alliance between {dip.Alliances[i].A} and {dip.Alliances[i].B} listed twice");
        foreach (var g in dip.Guarantees)
            if (!LivingCountry(g.Guarantor) || !LivingCountry(g.Protected) || g.Guarantor == g.Protected) Bad($"guarantee by {g.Guarantor} of {g.Protected}");
        var subjects = new HashSet<int>();
        foreach (var h in dip.Homages)
        {
            if (!LivingCountry(h.Overlord) || !LivingCountry(h.Subject) || h.Overlord == h.Subject) Bad($"homage of {h.Subject} to {h.Overlord}");
            if (!subjects.Add(h.Subject)) Bad($"{h.Subject} owes homage to two overlords");
        }
        foreach (var t in dip.Tributes)
            if (!Country(t.Payer) || !Country(t.Receiver) || t.Payer == t.Receiver || !Ok(t.Monthly)) Bad($"tribute from {t.Payer} to {t.Receiver}: {t.Monthly}");
        foreach (var call in dip.Calls)
        {
            var w = FindWar(call.WarId);
            if (w == null) Bad($"call to arms for war {call.WarId}, which is over");
            else if (SideOf(w, call.Called) != 0) Bad($"call to arms of {CountryName(call.Called)}, already in the {w.Name}");
        }
        foreach (var cd in dip.Countries)
            if (!double.IsFinite(cd.Trust) || !double.IsFinite(cd.Standing)) Bad($"trust {cd.Trust}, standing {cd.Standing}");
        foreach (var b in st.Battles)
            if (!Land(b.Province) || !Country(b.Attacker) || !Country(b.Defender)) Bad($"battle {b.Id}: province {b.Province}, sides {b.Attacker} and {b.Defender}");
        foreach (var o in st.Offers)
            if (FindWar(o.WarId) == null || !Country(o.From) || !Country(o.To)) Bad($"peace offer {o.Id}: war {o.WarId}, from {o.From} to {o.To}");
        foreach (var e in st.Events.Heap)
            if (e.Kind == EventKind.None || !Enum.IsDefined(e.Kind)) Bad($"scheduled event of unknown kind: {e}");
        foreach (var why in ClimateProblems()) Bad(why); // climate anomalies finite and bounded (Climate.cs)
        if (st.Business is { } bs)
        {
            // The realm's business: no open item refers to a dead asker, an ended war or a record that is gone.
            var ids = new HashSet<int>();
            foreach (var it in bs.Open.Concat(bs.Closed))
                if (!ids.Add(it.Id) || it.Id >= bs.NextId) Bad($"business item {it.Id}: duplicate id or not below next id {bs.NextId}");
            foreach (var it in bs.Open)
            {
                var kind = BusinessKinds.Get(it.Kind);
                if (kind == null) { Bad($"business item {it.Id}: unknown kind '{it.Kind}'"); continue; }
                if (it.Status != BusinessStatus.Open || !Country(it.To) || it.Lapses <= it.Arrives || it.Arrives < it.Sent)
                    Bad($"business item {it.Id} ({it.Kind}): status {it.Status}, to {it.To}, sent {it.Sent}, arrives {it.Arrives}, lapses {it.Lapses}");
                if (it.Arrives > st.Day) continue;
                if (!ActorExists(it.From)) Bad($"business item {it.Id} ({it.Kind}): the asker {it.From.Kind} {it.From.Id} is gone");
                int war = kind.War(this, it);
                if (war >= 0 && FindDispute(war) == null) Bad($"business item {it.Id} ({it.Kind}): war {war} is over");
                if (kind.Invalid(this, it) is { } why) Bad($"business item {it.Id} ({it.Kind}) is open but invalid: {why}");
            }
            foreach (var d in bs.Delegations)
                if (BusinessKinds.Get(d.Kind) == null || !Country(d.Country)) Bad($"delegation of '{d.Kind}' by {d.Country}: unknown kind or realm");
        }

        var chars = st.Characters;
        var living = new int[st.Houses.Count];
        for (int i = 0; i < chars.Count; i++)
        {
            var c = chars[i];
            if (i > 0 && chars[i - 1].Id >= c.Id) Bad($"characters not sorted by id at {i}");
            foreach (int id in c.Children.Append(c.Father).Append(c.Mother).Append(c.Spouse).Concat(c.Spouses))
                if (id >= 0 && Ch(id) == null) { Bad($"character {c.Id} ({c.Name}) refers to missing character {id}"); break; }
            if (c.House >= st.Houses.Count) Bad($"character {c.Id} ({c.Name}): house {c.House} does not exist");
            if (!c.Alive) continue;
            if (c.House >= 0 && c.House < living.Length) living[c.House]++;
            if (c.Country >= nc) Bad($"character {c.Id} ({c.Name}): country {c.Country} does not exist");
            if (Ch(c.Spouse) is { Alive: true } s && s.Spouse != c.Id) Bad($"character {c.Id} ({c.Name}) is married to {s.Id}, who is married to {s.Spouse}");
        }
        foreach (var h in st.Houses)
        {
            if (h.Living != living[h.Id]) Bad($"house {h.Id} ({h.Name}) counts {h.Living} living members, has {living[h.Id]}");
            if (!h.Extinct && Ch(h.Head) is not { Alive: true }) Bad($"house {h.Id} ({h.Name}): head {h.Head} is dead or missing");
        }
        if (SeaOn) CheckSeaInvariants(Bad); // the sea (Sea.cs)
        CheckRealmInvariants(Bad);
        CheckStructuresInvariants(Bad);
        CheckArmiesInvariants(Bad); // armies by source (Musters.cs)
        CheckAssemblyInvariants(Bad);
        CheckWagesInvariants(Bad); // wages (Wages.cs)
        CheckSettlementInvariants(Bad); // settlement (Settlement.cs)
        CheckFamilyInvariants(Bad); // family (Family.cs)
        CheckProductionInvariants(Bad); // production (Production.cs)
        CheckSuccessionInvariants(Bad);
        CheckCommitmentInvariants(Bad); // court commitments (Commitments.cs)
        CheckPersonsInvariants(Bad); // persons (PersonsInvariants.cs)
        CheckMoneyInvariants(Bad); // money (MoneyCoinage.cs)
        CheckFrontierInvariants(Bad); // frontiers: foundings and posts (Founding.cs)
        CheckRealmTieInvariants(Bad); // ties between rulers (TiesStart.cs)
        CheckLineageInvariants(Bad); // lineage succession (Lineage.cs)
        return problems;
    }
}
