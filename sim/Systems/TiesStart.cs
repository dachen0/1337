using System.Text.Json;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Commands of ties between rulers (Ties.cs).</summary>
public abstract record TieCommand(int Country) : Command(Country);

/// <summary>The realm renounces a tie it owes (a service tie is renounced as homage is; any other lapses unpaid).</summary>
public sealed record RenounceTieCmd(int Country, int Tie) : TieCommand(Country);

/// <summary>The realm demands a tie of tribute from the people of an unheld province next to its land, at tie_ask_share of their sum.</summary>
public sealed record DemandTieCmd(int Country, int Province) : TieCommand(Country);

/// <summary>
/// Ties at the start, the AI's demands on peoples without a state, the founding account's receipts from a people, the
/// lords' loyalty term, the commands and the invariants (docs/design/orders.md §1, v1 item 1).
/// </summary>
public sealed partial class Simulation
{
    static readonly bool tiesLedgerKeys = RegisterTiesLedger();

    static bool RegisterTiesLedger()
    {
        LedgerInfo.Register("tribute_paid", "Tribute paid", LedgerUnit.Gold, "Diplomacy", "Gold paid during the year on the realm's ties to overlords (coin, and goods at the payer's prices).", true);
        LedgerInfo.Register("tribute_received", "Tribute received", LedgerUnit.Gold, "Diplomacy", "Gold received during the year on ties owed to the realm (coin, and goods at the payer's prices).", true);
        LedgerInfo.Register("ties_lapsed", "Ties lapsed", LedgerUnit.Count, "Diplomacy", "Ties owed to the realm that lapsed during the year: refused, unpaid or not renewed at a death.", true);
        return true;
    }

    // ------------------------------------------------------------------ the start

    /// <summary>
    /// A new game with ties on (after the start history and the first accounts): the world's full tie records first
    /// (history/diplomacy.json "ties"), then every homage becomes a service tie at the homage's share, paid monthly as
    /// before, and every tribute a tribute tie at its share, ending only where the file gives an end. The generated world
    /// starts with none (its ties come from peaces, rebels and demands).
    /// </summary>
    internal void StartTies()
    {
        if (!RealmTiesOn) return;
        Dip.Ties = new TiesState { LogFromStart = true };
        var d = Data.StartDiplomacy;
        var byTag = new Dictionary<string, int>();
        foreach (var c in State.Countries) if (c.Alive) byTag.TryAdd(c.Tag, c.Id);
        int Id(string? tag) => tag != null && byTag.TryGetValue(tag, out var i) ? i : -1;
        int start = State.Day;
        var made = new HashSet<(int, int)>();
        foreach (var x in d.Ties.Concat(TieSetupsFromRecords(d)))
        {
            int o = Id(x.Overlord);
            if (o < 0) { StartHistoryNotes.Add($"tie {x.Id}: overlord {x.Overlord} is missing"); continue; }
            var grade = x.Grade switch { "gifts" => TieGrade.Gifts, "service" => TieGrade.Service, _ => TieGrade.Tribute };
            int every = x.Every is double e && e > 0 ? Math.Max(1, (int)Math.Round(e * 12)) : 12;
            var (pay, good) = TieSent(x.Sent);
            int since = Math.Min(start, HistorySetupData.SafeDay(x.Since) ?? start);
            if (!string.IsNullOrEmpty(x.Subject))
            {
                int s = Id(x.Subject);
                if (s < 0 || s == o) { StartHistoryNotes.Add($"tie {x.Id}: {x.Subject} is missing"); continue; }
                double share = x.Share ?? (grade == TieGrade.Service ? D.HomageShare : D.TributeShare);
                if (grade == TieGrade.Gifts && x.Share == null) share *= D.TieGiftsShare;
                var t = MakeTie(o, s, -1, grade, share, every, TieOrigin.Start, since, record: x.Id, payment: pay, good: good, announce: false);
                if (t != null) made.Add((o, s));
                continue;
            }
            foreach (int p in x.Provinces)
            {
                if (p < 0 || p >= Map.Count || Map.Provinces[p].Sea) continue;
                if (State.Provinces[p].Owner >= 0) { StartHistoryNotes.Add($"tie {x.Id}: province {p} is held by {CountryName(State.Provinces[p].Owner)}, not by a people"); continue; }
                double share = x.Share ?? (TieSubjectSum(o, -1, p, grade, 0) is var s0 && s0.Income > 0 ? D.TieAskShare * s0.Sum / s0.Income : 0);
                MakeTie(o, -1, p, grade, share, every, TieOrigin.Start, since, record: x.Id, payment: pay, good: good, announce: false);
            }
        }
        // A homage the record grades lower (tribute or gifts) is that tie, not a homage.
        Dip.Homages.RemoveAll(h => made.Contains((h.Overlord, h.Subject)) && !TiesOwedBy(h.Subject).Any(t => t.Overlord == h.Overlord && t.Grade == TieGrade.Service));
        foreach (var h in Dip.Homages.ToList())
            if (!made.Contains((h.Overlord, h.Subject)))
                MakeTie(h.Overlord, h.Subject, -1, TieGrade.Service, D.HomageShare, 1, TieOrigin.Start, h.Since, announce: false);
        foreach (var t in d.Tributes)
        {
            int x = Id(t.Payer), y = Id(t.Receiver);
            if (x < 0 || y < 0 || x == y || made.Contains((y, x))) continue;
            int until = t.Until != null && HistorySetupData.SafeDay(t.Until) is int u ? u : -1;
            MakeTie(y, x, -1, TieGrade.Tribute, t.Share, 1, TieOrigin.Start, Math.Min(start, HistorySetupData.SafeDay(t.Since) ?? start), until, announce: false);
        }
        Dip.Tributes.Clear();
        // A tie standing on the start date is in force between the present rulers: renewed by them. (The start's rulers'
        // reigns begin on the start date, their accession being unknown to the reign record; without this every
        // overlord would count as a new ruler whose tied people have not renewed, N = tie_new_ruler_factor.)
        foreach (var t in Dip.Ties.List) t.Renewed = start;
        BondsChanged();
    }

    /// <summary>
    /// The tie records of history/records.json (the globe's) that say more than diplomacy.json carries: a grade, what was
    /// sent, an interval, or a people. Each becomes a tie record of the start, which then stands instead of the plain
    /// homage or tribute between the same two (a record diplomacy.json lists by id wins). A people's record ties the
    /// polities it became and its provinces that nobody holds. Records of other kinds, disputed homages and records
    /// with nothing more are left to diplomacy.json.
    /// </summary>
    IEnumerable<TieSetup> TieSetupsFromRecords(DiplomacySetup d)
    {
        if (Data.StartRecords.Count == 0) yield break;
        var listed = new HashSet<string>(d.Ties.Select(x => x.Id));
        int read = 0, peoples = 0;
        foreach (var r in Data.StartRecords)
        {
            if (r.Type is not ("tributary" or "vassalage" or "tribute") || listed.Contains(r.Id)) continue;
            var x = r.Record;
            if (x.ValueKind != JsonValueKind.Object) continue;
            string? S(string k) => x.TryGetProperty(k, out var v) ? v.ValueKind switch
            {
                JsonValueKind.String => v.GetString(),
                JsonValueKind.Number => v.GetRawText(),
                _ => null,
            } : null;
            string? grade = S("grade"), sent = S("sent"), every = S("every");
            string? subject = S("vassal") ?? S("payer"), overlord = S("overlord") ?? S("payee");
            bool people = subject == null && r.Peoples.Count > 0;
            if (overlord == null || (grade == null && sent == null && every == null && !people)) continue;
            var setup = new TieSetup
            {
                Id = r.Id, Overlord = overlord, Grade = grade ?? (r.Type == "vassalage" ? "service" : "tribute"), Sent = sent,
                Every = double.TryParse(every, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var e) && e > 0 ? e : null,
                Since = TieRecordYear(S("since")),
            };
            read++;
            if (subject != null) { setup.Subject = subject; yield return setup; continue; }
            peoples++;
            foreach (var pe in r.Peoples)
            {
                foreach (var pol in pe.Polities)
                    yield return new TieSetup { Id = setup.Id, Overlord = overlord, Subject = pol, Grade = setup.Grade, Sent = sent, Every = setup.Every, Since = setup.Since };
                var free = pe.Provinces.Where(p => p >= 0 && p < Map.Count && !Map.Provinces[p].Sea && State.Provinces[p].Owner < 0).ToList();
                if (free.Count > 0)
                    yield return new TieSetup { Id = setup.Id, Overlord = overlord, Provinces = free, People = pe.People, Grade = setup.Grade, Sent = sent, Every = setup.Every, Since = setup.Since };
            }
        }
        StartHistoryNotes.Add($"ties: {read} records read from {HistorySetupData.RecordsPath} for their grade, goods, interval or people ({peoples} of peoples)");
    }

    /// <summary>"1300", "c. 1200 (tradition)", "14th c." as a start-of-year date ("1300.1.1"); "" when no year is named.</summary>
    static string TieRecordYear(string? since)
    {
        if (since == null) return "";
        var m = System.Text.RegularExpressions.Regex.Match(since, @"\b(\d{3,4})\b");
        return m.Success ? $"{m.Groups[1].Value}.1.1" : "";
    }

    /// <summary>
    /// Whether a court knows enough of a province's people to tie them (to demand, and to weigh the demand): the one
    /// place the known world plugs into ties. Today it asks the founding's <see cref="KnowsOf"/> (true everywhere). At the
    /// known world's next stage it becomes <c>Knows(court, province) &gt;= KnownGrade.Report</c> (who ruled there and
    /// roughly where, KnownWorldViews.cs); not wired while the known world is a shadow.
    /// </summary>
    public bool TieKnows(int court, int province) => KnowsOf(court, province);

    /// <summary>What a record says was sent: a market good named makes the due paid in it; gold, silver or coin in coin;
    /// labour or corvée in labour; grain, maize, rice or "in kind" in kind (grain from the bands with wealth W1 on, else
    /// what the payer's market holds); anything else (men, hostages, princesses) by the payer's region.</summary>
    (TiePayment?, int) TieSent(string? sent)
    {
        if (string.IsNullOrWhiteSpace(sent)) return (null, -1);
        string x = sent.ToLowerInvariant();
        string? id = x.Contains("fur") || x.Contains("spice") || x.Contains("ivory") || x.Contains("pepper") || x.Contains("rub") || x.Contains("lapis") || x.Contains("gem") || x.Contains("pearl") ? "luxuries"
            : x.Contains("cloth") || x.Contains("textile") || x.Contains("mantle") ? "cloth"
            : x.Contains("horse") || x.Contains("iron") || x.Contains("timber") || x.Contains("copper") ? "materials"
            : x.Contains("salt") ? "salt" : x.Contains("wine") ? "wine" : x.Contains("wool") ? "wool" : null;
        if (id != null)
            for (int g = 0; g < Data.MarketGoods.Count; g++)
                if (Data.MarketGoods[g].Id == id) return (TiePayment.Goods, g);
        if (x.Contains("gold") || x.Contains("silver") || x.Contains("coin") || x.Contains("mithqal") || x.Contains("dinar") || x.Contains("ducat")) return (TiePayment.Coin, -1);
        if (x.Contains("labour") || x.Contains("labor") || x.Contains("corvée") || x.Contains("corvee")) return (TiePayment.Labour, -1);
        if (x.Contains("grain") || x.Contains("maize") || x.Contains("rice") || x.Contains("millet") || x.Contains("in kind")) return (TiePayment.Goods, -1);
        return (null, -1);
    }

    // ------------------------------------------------------------------ the AI: peoples without a state

    /// <summary>
    /// Once a year (the founding's turn, before it): an AI court demands a tie of tribute from the people of each unheld
    /// province next to its land that it knows of and has not tied, where tie_ask_share of their sum is worth at least
    /// tie_min_due. Their sum accepts it (the ask is below it); in coinless country they pay in goods.
    /// </summary>
    internal void AiConsiderTies(int c)
    {
        if (TieS == null || IsPlayer(c) || ((State.Day + 7 * c) / 30) % 12 != c % 12) return;
        var country = State.Countries[c];
        if (!country.Alive || country.Capital < 0) return;
        List<int>? candidates = null;
        foreach (int p in ProvincesOf(c))
            foreach (int q in Map.Provinces[p].Neighbors)
                if (Unheld(q) && TotalPop(q) > 0.05 && TieKnows(c, q) && !(candidates ??= new()).Contains(q)) candidates.Add(q);
        if (candidates == null) return;
        candidates.Sort();
        foreach (int q in candidates)
        {
            if (CannotDemandTie(c, q, out var s) != null) continue;
            MakeTie(c, -1, q, TieGrade.Tribute, D.TieAskShare * s!.Sum / s.Income, 12, TieOrigin.Demand, announce: false);
        }
    }

    /// <summary>Why the realm cannot demand a tie of the people of province <paramref name="p"/> (null: it can; then
    /// <paramref name="sum"/> is their sum).</summary>
    public string? CannotDemandTie(int c, int p, out TieSum? sum)
    {
        sum = null;
        if (!RealmTiesOn || TieS == null) return "Ties are off (realm_ties_enabled)";
        if (c < 0 || c >= State.Countries.Count || !State.Countries[c].Alive) return "No such realm";
        if (!Unheld(p)) return State.Provinces[p].Owner >= 0 ? $"{CountryName(State.Provinces[p].Owner)} holds it" : "No people live there";
        if (!TieKnows(c, p)) return "We know nothing of that people";
        bool next = false;
        foreach (int q in Map.Provinces[p].Neighbors) if (!Map.Provinces[q].Sea && State.Provinces[q].Owner == c) { next = true; break; }
        if (!next) return "Their land does not border ours";
        foreach (var t in RealmTies) if (t.Subject < 0 && t.People == p && t.Overlord == c) return "They pay us already";
        var s = TieSubjectSum(c, -1, p, TieGrade.Tribute, 0);
        sum = s;
        if (s.Income <= 0) return "They have nothing to give";
        double due = D.TieAskShare * s.Sum;
        if (due < D.TieMinDue) return $"What they would pay ({Breakdown.Num(due, 2)} a year) is not worth sending for (at least {Breakdown.Num(D.TieMinDue, 1)})";
        return null;
    }

    // ------------------------------------------------------------------ the founding account (Founding.cs's hooks)

    /// <summary>
    /// The founding account with ties on (Founding.cs's hook in FoundingAccountFor): the people there pay a court what a
    /// tie yields, tie_ask_share of their sum at the court's reach and pull, and not a settled domain's rent and tax; and
    /// a tie is the alternative to the post, which yields the same without the post's men and works. So the receipts
    /// line reads the tie's yield, the alternative is counted against it, and what is left to weigh is the settlers
    /// against the post's cost.
    /// </summary>
    internal void TieFoundingAccount(FoundingAccount a)
    {
        var s = TieSubjectSum(a.Country, -1, a.Province, TieGrade.Tribute, 0);
        double yield = D.TieAskShare * s.Sum;
        double ann = Frontier.Annuity(a.Rate, a.Horizon);
        a.Receipts = yield / 12;
        a.PvReceipts = yield * ann;
        a.Net = a.PvReceipts + a.PvSettlers - a.PvPay - a.OneOff - TieAlternative(a);
    }

    /// <summary>The present value of the tie the court could have instead of the post (its receipts without the post).</summary>
    double TieAlternative(FoundingAccount a) => a.PvReceipts;

    /// <summary>The founding account as lines with ties on (Founding.cs's hook in FoundingBreakdown).</summary>
    internal Breakdown TieFoundingBreakdown(FoundingAccount a)
    {
        var b = new Breakdown();
        var s = TieSubjectSum(a.Country, -1, a.Province, TieGrade.Tribute, 0);
        b.Base($"Receipts from the people there: what a tie yields, {Breakdown.Num(D.TieAskShare * 100, 0)}% of their sum ({Breakdown.Num(s.Sum, 2)} a year: " +
               $"pull {Breakdown.Num(s.Pull, 2)} at {(TieInReach(s.Days) ? Breakdown.Num(s.Days, 0) + " courier days" : "beyond reach")}), over {a.Horizon} years", a.PvReceipts);
        b.Add("A tie instead, without the post: the same people pay the same", -TieAlternative(a));
        if (a.PvSettlers > 0)
            b.Add($"Settlers: {Breakdown.Num(Math.Min(a.Landless, a.Room), 1)}k of our {Breakdown.Num(a.Landless, 1)}k landless next door (room for {Breakdown.Num(a.Room, 1)}k), at most {Breakdown.Num(a.SettlersPerYear, 1)}k a year, {Breakdown.Num(a.SettlerYield, 3)} a month per thousand", a.PvSettlers);
        else b.Note($"Settlers: none counted ({a.SettlersNote ?? "none would come"})");
        b.Add($"The post: {a.Men:N0} men at {Breakdown.Num(a.PayPerMan * 1000, 1)} a month per 1,000 ({Breakdown.Num(a.PostPay, 2)} a month), over {a.Horizon} years", -a.PvPay);
        b.Add($"Founding: the men's pay for {Breakdown.Num(a.MarchDays, 0)} days' march and {Breakdown.Num(a.WorkDays, 0)} days' work, and the works ({Breakdown.Num(a.Works, 1)})", -a.OneOff);
        b.Note($"Discounted at {Breakdown.Num(a.Rate * 100, 1)}% a year, the realm's borrowing rate");
        foreach (var x in a.Claims) b.Note($"Claimed by {CountryName(x.Claimant)}: {ClaimProvenance(x)}");
        b.Note("A people that does not hold its land as tenants pays what fear of the court gets from it, post or no post (orders.md §1)");
        return b;
    }

    // ------------------------------------------------------------------ the lords' loyalty

    /// <summary>"Our king pays tribute to X": each tie the realm owes, more if to another faith (orders.md §1).</summary>
    [RealmHook(RealmHookKind.Loyalty, order: 60)]
    double TiesLoyalty(Lord l, Breakdown? b)
    {
        if (TieS == null || l.Realm < 0 || l.Realm >= State.Countries.Count) return 0;
        double v = 0;
        foreach (var t in TieS.List)
        {
            if (t.Subject != l.Realm || t.Open) continue;
            bool faith = State.Countries[t.Overlord].Religion != State.Countries[t.Subject].Religion;
            double x = faith ? D.TieLoyaltyFaith : D.TieLoyalty;
            if (x == 0) continue;
            v += x;
            b?.Add($"Our king pays {GradeName(t.Grade)} to {CountryName(t.Overlord)}{(faith ? ", of another faith" : "")}", x);
        }
        return v;
    }

    // ------------------------------------------------------------------ counsel (Counsel.cs's hooks)

    /// <summary>Gold a month the realm receives (+) or pays (−) on ties other than service (service is counted as homage).</summary>
    internal double TieObligations(int r)
    {
        double v = 0;
        foreach (var t in RealmTies)
        {
            if (t.Open || t.Grade == TieGrade.Service) continue;
            double m = TieDueNow(t) / 12;
            if (t.Overlord == r) v += m;
            if (t.Subject == r) v -= m;
        }
        return v;
    }

    /// <summary>The realm's standing ties other than service, as counsel's notes.</summary>
    internal void TieNotes(int r, List<string> notes)
    {
        foreach (var t in RealmTies)
        {
            if (t.Grade == TieGrade.Service || t.Subject < 0) continue;
            string until = t.Until >= 0 ? $" until {new Date(t.Until).ToShort()}" : "";
            if (t.Subject == r) notes.Add($"We pay {CountryName(t.Overlord)} {GradeName(t.Grade)}, {Breakdown.Num(TieDueNow(t) / 12, 1)} a month{until}");
            if (t.Overlord == r) notes.Add($"{CountryName(t.Subject)} pays us {GradeName(t.Grade)}, {Breakdown.Num(TieDueNow(t) / 12, 1)} a month{until}");
        }
    }

    // ------------------------------------------------------------------ commands

    CommandResult DoTie(TieCommand c)
    {
        if (!RealmTiesOn || TieS == null) return CommandResult.Fail("Ties are off (realm_ties_enabled)");
        switch (c)
        {
            case RenounceTieCmd r:
            {
                if (CannotRenounceTie(r.Country, r.Tie) is { } why) return CommandResult.Fail(why);
                var t = TieById(r.Tie)!;
                if (t.Grade == TieGrade.Service && !t.Open && OverlordOf(t.Subject) == t.Overlord) return Execute(new RenounceHomageCmd(r.Country));
                TieS.Counts.Refused++;
                Post(MessageKind.Major, $"The ruler of {CountryName(t.Subject)} renounced the {GradeName(t.Grade)} owed to {CountryName(t.Overlord)}.", t.Subject, t.Overlord);
                ChronicleTag("tie_refused", Importance.Notable);
                int o = t.Overlord;
                var s = TieSubjectSum(t, fresh: true);
                var grade = t.Grade;
                EndTie(t, TieEndReason.Renounced, grievance: true);
                TiePunish(o, r.Country, grade, s, TieOverlordSide(o, s));
                return CommandResult.Done();
            }
            case DemandTieCmd x:
            {
                if (CannotDemandTie(x.Country, x.Province, out var s) is { } why) return CommandResult.Fail(why);
                var t = MakeTie(x.Country, -1, x.Province, TieGrade.Tribute, D.TieAskShare * s!.Sum / s.Income, 12, TieOrigin.Demand);
                return t == null ? CommandResult.Fail("No tie could be made") : CommandResult.Done($"The people of {ProvinceName(x.Province)} will pay {Breakdown.Num(TieDueNow(t), 1)} gold a year.");
            }
            default: return CommandResult.Fail("Unknown command");
        }
    }

    /// <summary>Why the realm cannot renounce the tie (null: it can).</summary>
    public string? CannotRenounceTie(int c, int id)
    {
        if (!RealmTiesOn || TieS == null) return "Ties are off (realm_ties_enabled)";
        var t = TieById(id);
        if (t == null) return "No such tie";
        if (t.Subject != c) return "We do not owe that tie";
        return null;
    }

    // ------------------------------------------------------------------ invariants (Invariants.cs)

    void CheckRealmTieInvariants(Action<string> bad)
    {
        var ts = Dip.Ties;
        if (ts == null) return;
        if (!RealmTiesOn) { if (ts.List.Count > 0) bad("ties: ties with realm_ties_enabled off"); return; }
        if (Dip.Tributes.Count > 0) bad($"ties: {Dip.Tributes.Count} tributes outside the ties");
        int last = 0;
        var service = new HashSet<int>();
        var pairs = new HashSet<(int, int, int)>();
        foreach (var t in ts.List)
        {
            if (t.Id <= last || t.Id >= ts.NextId) bad($"ties: tie {t.Id} out of order");
            last = t.Id;
            if (t.Overlord < 0 || t.Overlord >= State.Countries.Count || !State.Countries[t.Overlord].Alive) bad($"ties: tie {t.Id} to no living overlord ({t.Overlord})");
            if (t.Subject >= 0 && (t.Subject >= State.Countries.Count || !State.Countries[t.Subject].Alive)) bad($"ties: tie {t.Id} of no living subject ({t.Subject})");
            if (t.Subject < 0 && (t.People < 0 || t.People >= Map.Count || Map.Provinces[t.People].Sea)) bad($"ties: tie {t.Id} of no people ({t.People})");
            if (t.Subject == t.Overlord) bad($"ties: tie {t.Id} of {t.Subject} to itself");
            if (!(t.Share >= 0) || !double.IsFinite(t.Share) || !(t.Arrears >= 0) || !double.IsFinite(t.Arrears) || t.EveryMonths < 1) bad($"ties: tie {t.Id} share {t.Share}, arrears {t.Arrears}, every {t.EveryMonths}");
            if (!pairs.Add((t.Overlord, t.Subject, t.Subject >= 0 ? -1 : t.People))) bad($"ties: two ties of {t.Subject}/{t.People} to {t.Overlord}");
            // The log's record of the present grade (TiesLog.cs).
            if (t.GradeSince > State.Day || !double.IsFinite(t.Days) || !double.IsFinite(t.StartDays) || !double.IsFinite(t.StartStrength)
                || !(t.LifeDue >= 0) || !(t.LifePaid >= 0) || !double.IsFinite(t.LifeDue) || !double.IsFinite(t.LifePaid) || t.CallsAnswered < 0 || t.CallsRefused < 0 || !(t.MenSent >= 0))
                bad($"ties: tie {t.Id} record: since {t.GradeSince}, days {t.Days}/{t.StartDays}, strength {t.StartStrength}, due {t.LifeDue}, paid {t.LifePaid}, calls {t.CallsAnswered}/{t.CallsRefused}, men {t.MenSent}");
            if (t.Grade != TieGrade.Service && (t.CallsAnswered > 0 || t.CallsRefused > 0)) bad($"ties: tie {t.Id} of {GradeName(t.Grade)} answered calls");
            if (t.Grade == TieGrade.Service)
            {
                if (t.Subject < 0) bad($"ties: tie {t.Id}: a people owes no service");
                else if (!service.Add(t.Subject)) bad($"ties: {CountryName(t.Subject)} owes service to two overlords");
                bool view = Dip.Homages.Exists(h => h.Overlord == t.Overlord && h.Subject == t.Subject);
                if (view == t.Open) bad($"ties: tie {t.Id} ({(t.Open ? "open" : "standing")}) {(view ? "has" : "lacks")} its homage");
            }
        }
        foreach (var h in Dip.Homages)
            if (!ts.List.Exists(t => t.Grade == TieGrade.Service && !t.Open && t.Overlord == h.Overlord && t.Subject == h.Subject))
                bad($"ties: homage of {CountryName(h.Subject)} to {CountryName(h.Overlord)} without its service tie");
        // The log: in the order ended, each entry within its life, finite, its reason one the code gives.
        int prev = int.MinValue, lowered = 0;
        foreach (var e in ts.Ended)
        {
            if (e.Ended < prev || e.Ended > State.Day || e.Made > e.Ended || e.TieId <= 0 || e.TieId >= ts.NextId) bad($"ties: log entry of tie {e.TieId} made {e.Made}, ended {e.Ended} (after {prev})");
            prev = e.Ended;
            if (!double.IsFinite(e.Days) || !double.IsFinite(e.Strength) || !double.IsFinite(e.Share) || !(e.Paid >= 0) || !(e.Due >= 0) || !double.IsFinite(e.Paid) || !double.IsFinite(e.Due) || !(e.MenSent >= 0))
                bad($"ties: log entry of tie {e.TieId}: days {e.Days}, strength {e.Strength}, paid {e.Paid} of {e.Due}, men {e.MenSent}");
            if (!Enum.IsDefined(e.Why)) bad($"ties: log entry of tie {e.TieId} ended for no known reason ({(int)e.Why})");
            if (e.Why == TieEndReason.RenewedLower) lowered++;
        }
        if (ts.LogFromStart && ts.Ended.Count - lowered != ts.Counts.Ended) bad($"ties: {ts.Ended.Count - lowered} ended ties in the log, {ts.Counts.Ended} counted");
        if (ts.LogFromStart && lowered != ts.Counts.RenewedLower) bad($"ties: {lowered} grades renewed lower in the log, {ts.Counts.RenewedLower} counted");
        var c = ts.Counts;
        for (int g = 0; g < c.GoodsSent.Length; g++)
            if (Math.Abs(c.GoodsSent[g] - c.GoodsArrived[g]) > 1e-6 * Math.Max(1, c.GoodsSent[g])) bad($"ties: good {g} sent {c.GoodsSent[g]}, arrived {c.GoodsArrived[g]}");
    }
}
