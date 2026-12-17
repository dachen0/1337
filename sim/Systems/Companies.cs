using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Hires a free company for a contract (the first month's price in advance).</summary>
public sealed record HireCompanyCmd(int Country, int Company) : ArmiesCommand(Country);
/// <summary>Releases a hired company from its contract now (it becomes a free company where it stands).</summary>
public sealed record ReleaseCompanyCmd(int Country, int Company) : ArmiesCommand(Country);
/// <summary>Pays a hired company the arrears it is owed.</summary>
public sealed record PayArrearsCmd(int Country, int Company) : ArmiesCommand(Country);
/// <summary>Pays a free company to leave the realm's lands alone for some years.</summary>
public sealed record BuyOffCompanyCmd(int Country, int Company) : ArmiesCommand(Country);

/// <summary>
/// The free companies (docs/design/armies.md, research economy §3): captains and their men who fight for whoever pays,
/// monthly. Unpaid they desert, plunder where they stand, take the enemy's pay or leave; without an employer they roam
/// and ravage until hired, broken or bought off. They grow out of long wars (paid men discharged together, bands
/// formed in the war zone) and dwindle in long peace. A crown with money and administration keeps some in peace,
/// and one kept long enough becomes part of its household: the standing army, without a date.
/// </summary>
public sealed partial class Simulation
{
    public Company? CompanyById(int id)
    {
        foreach (var c in Mu.Companies) if (c.Id == id) return c;
        return null;
    }

    public Company? CompanyOf(Army a)
    {
        if (a.Source != ArmySource.Company) return null;
        foreach (var c in Mu.Companies) if (c.Id == a.SourceId) return c;
        return null;
    }

    string CompanyLine(Company co)
    {
        var cap = Ch(co.Captain);
        string led = cap != null ? $"led by {FullName(cap)}" : "between captains";
        string pay = co.MonthsUnpaid > 0 ? $"unpaid for {co.MonthsUnpaid} months ({co.Arrears:F0} gold owed)" : $"paid {co.Price:F1} gold a month";
        return $"{co.Name}, {led}: {pay}, contract until {new Date(co.ContractEnds)}.";
    }

    /// <summary>Gold a month a company asks: its men's wages and the captain's premium.</summary>
    public double CompanyPrice(Company co) => co.Men * SourceRate(Compositions.Company) * AMR.CompanyPremium / 1000;

    /// <summary>The world's scale for company sizes: mean thousands of people per land province against the reference.</summary>
    double CompanyScale()
    {
        double pop = 0;
        int land = 0;
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            if (Map.Provinces[p].Sea) continue;
            land++;
            pop += TotalPop(p);
        }
        return Math.Clamp(pop / Math.Max(1, land) / AMR.CompanyReferencePop, AMR.CompanyScaleMin, AMR.CompanyScaleMax);
    }

    double NewCompanyMen(double scale) =>
        Math.Max(AMR.CompanyMinMen * 2, AMR.CompanyMen * scale * (1 + AMR.CompanyMenSpread * (2 * Mu.Rng.NextDouble() - 1)));

    /// <summary>The companies at large at the start: a share of the world's people, in companies of the world's scale.</summary>
    void SeedCompanies()
    {
        double pop = 0;
        var land = new List<int>();
        for (int p = 0; p < State.Provinces.Length; p++)
        {
            if (Map.Provinces[p].Sea || State.Provinces[p].Owner < 0) continue;
            land.Add(p);
            pop += TotalPop(p) * 1000;
        }
        if (land.Count == 0) return;
        double scale = CompanyScale();
        double men = pop * AMR.CompanyStartShare;
        while (men > AMR.CompanyMinMen * 2)
        {
            double size = Math.Min(men, NewCompanyMen(scale));
            men -= size;
            int at = land[Mu.Rng.Next(land.Count)];
            NewCompany(at, size, "");
        }
    }

    Company NewCompany(int location, double men, string origin)
    {
        var co = new Company { Id = Mu.NextCompanyId++, Men = Math.Round(men), Location = location, Formed = State.Day };
        NewCaptain(co);
        co.Name = CompanyName(co);
        Mu.Companies.Add(co);
        Mu.Stats.CompaniesFormed++;
        co.Token++;
        Schedule(State.Day + 30, EventKind.CompanyPay, co.Id, co.Token);
        MusterVersion++;
        if (origin.Length > 0 && State.Provinces[location].Owner is int o && o >= 0 && IsPlayer(o))
            Post(MessageKind.Info, $"{co.Name} ({co.Men:N0} men) has formed at {ProvinceName(location)}: {origin}.", o);
        return co;
    }

    /// <summary>A captain: a man of the culture where the company stands, founder of his own house.</summary>
    void NewCaptain(Company co)
    {
        int p = co.Location >= 0 ? co.Location : 0;
        int culture = 0, religion = 0;
        double best = -1;
        foreach (var g in State.Provinces[p].Pops)
            if (g.Size > best) { best = g.Size; culture = g.Culture; religion = g.Religion; }
        var names = NamesFor(culture);
        var house = NewHouse(names.HouseName(Mu.Rng), culture, religion, -1);
        int age = 28 + Mu.Rng.Next(20);
        var cap = NewCharacter(names.Pick(Mu.Rng, false), false, State.Day - age * 365 - Mu.Rng.Next(365), house.Id, culture, religion, -1);
        house.Founder = cap.Id;
        GenerateSkills(cap, null, null);
        PickPersonality(cap);
        StartLife(cap);
        co.Captain = cap.Id;
    }

    string CompanyName(Company co)
    {
        var cap = Ch(co.Captain);
        string[] kinds = { "Company", "Great Company", "White Company", "Company of the Star", "Free Company", "Company of the Rose", "Black Band", "Company of the Hat" };
        string kind = kinds[co.Id % kinds.Length];
        return cap != null ? $"{kind} of {cap.Name} {HouseName(cap.House)}" : $"The {kind}";
    }

    // ------------------------------------------------------------------ hiring

    /// <summary>March days from a company to the nearest province the country controls (an estimate by distance), and that province.</summary>
    (double Days, int Province) CompanyReach(Company co, int c)
    {
        int from = co.Location;
        if (co.ArmyId >= 0 && ArmyById(co.ArmyId) is { } a) from = a.Location;
        double best = double.PositiveInfinity;
        int bp = -1;
        foreach (int p in ProvincesOf(c))
        {
            if (State.Provinces[p].Controller != c) continue;
            double d = Map.CenterDistance(from, p) / D.MovePixelsPerDay * Map.MinMovementCost;
            if (d < best || (d == best && p < bp)) { best = d; bp = p; }
        }
        return (best, bp);
    }

    public string? CannotHire(int c, Company? co)
    {
        if (co == null) return "No such company";
        if (co.Employer == c) return $"{co.Name} already serves us";
        if (co.Employer >= 0) return $"{co.Name} serves {CountryName(co.Employer)}";
        var (days, p) = CompanyReach(co, c);
        if (p < 0) return "We hold no land to receive them";
        if (days > AMR.HireReachDays) return $"{co.Name} is about {days:F0} days away (they come from {AMR.HireReachDays:F0})";
        double price = CompanyPrice(co);
        if (State.Countries[c].Treasury < price) return $"Not enough gold for the first month in advance (need {price:F0})";
        if (TroopsUnpaid(c)) return "The crown's men are already unpaid: no captain will sign";
        return null;
    }

    CommandResult DoHireCompany(HireCompanyCmd h)
    {
        var co = CompanyById(h.Company);
        var why = CannotHire(h.Country, co);
        if (why != null) return CommandResult.Fail(why);
        var (_, at) = CompanyReach(co!, h.Country);
        double price = CompanyPrice(co!);
        PayCompany(h.Country, co!, price, "company_hire");
        Hire(co!, h.Country, at);
        if (IsPlayer(h.Country) || co!.Captain < 0) return CommandResult.Done($"Hired {co!.Name}: {co.Men:N0} men for {price:F1} gold a month, until {new Date(co.ContractEnds)}.");
        return CommandResult.Done();
    }

    void Hire(Company co, int c, int at)
    {
        var a = CreateArmy(c, at, Math.Max(1, (int)Math.Ceiling(co.Men / D.RegimentSize)), 1.0);
        a.Men = co.Men;
        a.Source = ArmySource.Company;
        a.SourceId = co.Id;
        a.PayRate = SourceRate(Compositions.Company) * AMR.CompanyPremium;
        a.Name = co.Name;
        if (Ch(co.Captain) is { Alive: true } cap && ArmyCommandedBy(cap.Id) == null) a.Commander = cap.Id;
        if (co.LastEmployer == c && State.Day - co.ContractEnds <= 60) co.Rehired++;
        else co.ServingSince = State.Day;
        co.Employer = c;
        co.ArmyId = a.Id;
        co.Location = at;
        co.Hired = State.Day;
        co.ContractEnds = State.Day + AMR.ContractDays;
        co.Price = CompanyPrice(co);
        co.MonthsUnpaid = 0;
        co.Arrears = 0;
        co.Renew = false;
        co.Contracts++;
        co.Token++;
        Schedule(State.Day + 30, EventKind.CompanyPay, co.Id, co.Token);
        Schedule(co.ContractEnds, EventKind.CompanyContractEnds, co.Id, co.Token);
        Mu.Stats.CompaniesHired++;
        CloseRequestsFor(MusterRequestKind.Offer, co.Id, answered: true);
        MusterVersion++;
    }

    /// <summary>The company leaves its employer's service where it stands and becomes free.</summary>
    void Discharge(Company co, string why, bool quiet = false)
    {
        int c = co.Employer;
        var a = ArmyById(co.ArmyId);
        if (a != null)
        {
            co.Men = a.Men;
            co.Location = a.Location;
            if (a.Commander >= 0 && a.Commander != co.Captain) a.Commander = -1;
            RemoveArmy(a);
        }
        if (co.Hired >= 0) { Mu.Stats.ContractDaysSum += State.Day - co.Hired; Mu.Stats.ContractsEnded++; }
        co.LastEmployer = c;
        co.Employer = -1;
        co.ArmyId = -1;
        co.Hired = -1;
        co.MonthsUnpaid = 0;
        co.Arrears = 0;
        co.Token++;
        Schedule(State.Day + 30, EventKind.CompanyPay, co.Id, co.Token);
        CloseRequestsFor(MusterRequestKind.Arrears, co.Id, why: $"{co.Name} is no longer in our pay");
        CloseRequestsFor(MusterRequestKind.ContractEnding, co.Id, why: $"{co.Name} is no longer in our pay");
        MusterVersion++;
        if (!quiet && c >= 0 && IsPlayer(c)) Post(MessageKind.Info, $"{co.Name} leaves our service: {why}.", c);
    }

    CommandResult DoReleaseCompany(ReleaseCompanyCmd r)
    {
        var co = CompanyById(r.Company);
        if (co == null || co.Employer != r.Country) return CommandResult.Fail("That company does not serve us");
        if (ArmyById(co.ArmyId) is { } a && InBattle(a)) return CommandResult.Fail("Not during a battle");
        if (ArmyById(co.ArmyId) is { Fleet: > 0 }) return CommandResult.Fail($"{co.Name} is aboard ship: release it when it has landed");
        if (co.MonthsUnpaid > 0) return CommandResult.Fail($"{co.Name} will not go before it is paid its arrears ({co.Arrears:F0} gold)");
        Discharge(co, "released from its contract", quiet: true);
        return CommandResult.Done($"Released {co.Name}.");
    }

    CommandResult DoPayCompanyArrears(PayArrearsCmd p)
    {
        var co = CompanyById(p.Company);
        if (co == null || co.Employer != p.Country) return CommandResult.Fail("That company does not serve us");
        if (co.Arrears <= 0) return CommandResult.Fail($"{co.Name} is owed nothing");
        var c = State.Countries[p.Country];
        if (c.Treasury < co.Arrears) return CommandResult.Fail($"Not enough gold (need {co.Arrears:F0})");
        PayCompany(p.Country, co, co.Arrears, "company_arrears_paid");
        co.Arrears = 0;
        co.MonthsUnpaid = 0;
        CloseRequestsFor(MusterRequestKind.Arrears, co.Id, answered: true);
        MusterVersion++;
        return CommandResult.Done($"Paid {co.Name} its arrears.");
    }

    public double BuyOffPrice(Company co) => AMR.BuyOffMonths * CompanyPrice(co);

    public string? CannotBuyOff(int c, Company? co)
    {
        if (co == null) return "No such company";
        if (co.Employer >= 0) return $"{co.Name} is in {CountryName(co.Employer)}'s pay";
        var o = State.Provinces[co.Location].Owner;
        if (o != c && !(co.Location >= 0 && Map.Provinces[co.Location].Neighbors.Any(n => State.Provinces[n].Owner == c)))
            return $"{co.Name} is not on or near our lands";
        double price = BuyOffPrice(co);
        if (State.Countries[c].Treasury < price) return $"Not enough gold (they want {price:F0})";
        return null;
    }

    CommandResult DoBuyOff(BuyOffCompanyCmd b)
    {
        var co = CompanyById(b.Company);
        var why = CannotBuyOff(b.Country, co);
        if (why != null) return CommandResult.Fail(why);
        double price = BuyOffPrice(co!);
        PayCompany(b.Country, co!, price, "");
        co!.BoughtOffBy = b.Country;
        co.BoughtOffUntil = State.Day + (int)(AMR.BuyOffYears * 365);
        Mu.Stats.CompaniesBoughtOff++;
        Ledger.Track("company_buy_off", price, b.Country);
        MoveCompanyAway(co!);
        MusterVersion++;
        if (IsPlayer(b.Country) || State.Provinces[co.Location].Owner >= 0)
            Post(MessageKind.Info, $"{CountryName(b.Country)} paid {co.Name} {price:F0} gold to leave its lands.", b.Country);
        return CommandResult.Done();
    }

    // ------------------------------------------------------------------ the company's month

    /// <summary>A company's monthly day: pay and arrears if hired; ravaging, wandering, dwindling or breaking if free.</summary>
    void CompanyMonth(int id, int token)
    {
        var co = CompanyById(id);
        if (co == null || co.Token != token) return;
        int mine = ++co.Token;
        if (Ch(co.Captain) is not { Alive: true })
        {
            NewCaptain(co);
            if (ArmyById(co.ArmyId) is { } led && led.Commander < 0) led.Commander = co.Captain;
        }
        if (co.Employer >= 0) HiredMonth(co);
        else FreeMonth(co);
        if (!Mu.Companies.Contains(co)) return;
        if (co.Men < AMR.CompanyMinMen) { Dissolve(co, "too few men are left"); return; }
        if (co.Token != mine) return; // hired, discharged or gone over: already rescheduled
        Schedule(State.Day + 30, EventKind.CompanyPay, co.Id, co.Token);
        if (co.Employer >= 0) Schedule(Math.Max(State.Day + 1, co.ContractEnds), EventKind.CompanyContractEnds, co.Id, co.Token);
    }

    void HiredMonth(Company co)
    {
        int c = co.Employer;
        var a = ArmyById(co.ArmyId);
        if (a == null || !State.Countries[c].Alive)
        {
            // Destroyed in the field (or the employer is no more): the survivors scatter.
            co.Employer = -1;
            co.ArmyId = -1;
            if (a == null) { Mu.Stats.CompaniesBroken++; Dissolve(co, "it was destroyed in the field"); }
            return;
        }
        co.Men = a.Men;
        co.Location = a.Location;
        if (!TroopsUnpaid(c)) { ReceiveCompanyPay(co, co.Price); co.MonthsUnpaid = 0; co.Arrears = 0; return; }
        co.MonthsUnpaid++;
        co.Arrears += co.Price;
        int beyond = co.MonthsUnpaid - AMR.CompanyGraceMonths;
        if (beyond > 0)
        {
            double gone = a.Men * Math.Min(0.5, AMR.CompanyUnpaidDesertion * beyond);
            a.Men -= gone;
            co.Men = a.Men;
        }
        if (AsksMuster(c, MusterRequestKind.Arrears) && RequestsAbout(co.Id, MusterRequestKind.Arrears).Count == 0)
            RaiseRequest(MusterRequestKind.Arrears, c, co.Id, co.Arrears);
        if (a.Fleet > 0) return; // aboard ship (Sea.cs): no land to plunder and nowhere to go until they land
        if (co.MonthsUnpaid >= AMR.CompanyPlunderAfter)
        {
            // Unpaid: they take it from the land where they stand, the employer's own included.
            Mu.Stats.UnpaidPlunderMonths++;
            double got = Ravage(co, a.Location, a.Men, AMR.CompanyUnpaidPlunder);
            co.Arrears = Math.Max(0, co.Arrears - got);
            if (IsPlayer(c)) { Post(MessageKind.Bad, $"{co.Name}, unpaid for {co.MonthsUnpaid} months, plunders {ProvinceName(a.Location)}.", c); ChronicleTag("company", Importance.Minor, new[] { a.Location }); }
        }
        if (co.MonthsUnpaid >= AMR.CompanyTurnAfter && TryTurnCoat(co, a)) return;
        if (co.MonthsUnpaid >= AMR.CompanyLeaveAfter && Mu.Rng.Chance(AMR.CompanyLeaveChance))
        {
            Mu.Stats.CompaniesDeserted++;
            Discharge(co, $"unpaid for {co.MonthsUnpaid} months, it has gone its own way");
        }
    }

    /// <summary>An unpaid company takes the pay of its employer's enemy, if one can pay it (an AI enemy decides by its budget).</summary>
    bool TryTurnCoat(Company co, Army a)
    {
        int c = co.Employer;
        foreach (var w in WarsOf(c))
        {
            var enemies = SideOf(w, c) == 1 ? w.Defenders : w.Attackers;
            foreach (int e in enemies.OrderBy(x => x))
            {
                if (!State.Countries[e].Alive || TroopsUnpaid(e) || State.Countries[e].Treasury < 2 * co.Price) continue;
                if (IsPlayer(e) && AsksMuster(e, MusterRequestKind.Offer))
                {
                    if (RequestsAbout(co.Id, MusterRequestKind.Offer).Count == 0) RaiseRequest(MusterRequestKind.Offer, e, co.Id, co.Price);
                    continue;
                }
                if (AiMilitaryBudget(State.Countries[e]) - ArmyUpkeep(e) < co.Price) continue;
                // Over to the enemy, where they stand.
                Mu.Stats.CompaniesTurned++;
                PayCompany(e, co, co.Price, "");
                if (IsPlayer(c)) { Post(MessageKind.Bad, $"{co.Name}, unpaid for {co.MonthsUnpaid} months, has gone over to {CountryName(e)}!", c, e); ChronicleTag("company", Importance.Notable, new[] { a.Location }); }
                if (co.Hired >= 0) { Mu.Stats.ContractDaysSum += State.Day - co.Hired; Mu.Stats.ContractsEnded++; }
                int at = a.Location;
                if (a.Commander >= 0 && a.Commander != co.Captain) a.Commander = -1;
                RemoveArmy(a);
                co.Employer = -1;
                co.ArmyId = -1;
                co.LastEmployer = c;
                Hire(co, e, at);
                return true;
            }
        }
        return false;
    }

    void FreeMonth(Company co)
    {
        int p = co.Location;
        // Broken by an army far stronger than the band standing with it (anyone's: a company at large is everyone's enemy).
        double strongest = 0;
        int by = -1;
        foreach (var a in ArmiesAt(p))
            if (!a.Retreating && a.Men > strongest) { strongest = a.Men; by = a.Owner; }
        if (by >= 0 && strongest >= AMR.BreakRatio * co.Men)
        {
            co.Men *= 1 - AMR.BreakLoss;
            Mu.Stats.CompaniesBroken++;
            if (IsPlayer(by)) Post(MessageKind.Good, $"Our men broke {co.Name} at {ProvinceName(p)}.", by);
            if (co.Men < AMR.CompanyMinMen * 2) { Dissolve(co, $"broken by {CountryName(by)}'s army"); return; }
            MoveCompanyAway(co);
            return;
        }
        co.Men *= 1 - AMR.CompanyIdleDecay;
        bool shunned = co.BoughtOffBy >= 0 && State.Day < co.BoughtOffUntil && State.Provinces[p].Owner == co.BoughtOffBy;
        if (shunned) { MoveCompanyAway(co); return; }
        if (State.Provinces[p].Owner >= 0)
        {
            double got = Ravage(co, p, co.Men, 1);
            Pay(MarketAt(p), Holder.Company(co.Id), MoneyCause.CompanyRavage, got); // the ledger (MoneyLedger*.cs): off, as before
        }
        Wander(co);
        OfferService(co);
    }

    /// <summary>
    /// Lays waste where the company stands and takes what it can carry (plunder and protection money). Returns the gold. A
    /// seam for the ledger: the gold is made from devastation times people, not taken from a stock (no payer yet).
    /// </summary>
    double Ravage(Company co, int p, double men, double intensity)
    {
        var ps = State.Provinces[p];
        if (ps.Owner < 0) return 0;
        double before = ps.Devastation;
        double strength = Math.Min(1.5, men / Math.Max(1, TotalPop(p) * 1000 * D.DevastationRaidMenPerHead));
        AddDevastation(ps, AMR.CompanyRoamRavage * strength * intensity);
        double gold = (ps.Devastation - before) * TotalPop(p) * D.PlunderPerPop * (1 + AMR.CompanyExtort);
        Mu.Stats.CompanyPlunder += gold;
        Ledger.Track("company_ravage", ps.Devastation - before, ps.Owner);
        if (co.Employer < 0 && IsPlayer(ps.Owner) && intensity >= 1)
        {
            Post(MessageKind.Bad, $"{co.Name} ({co.Men:N0} men) ravages {ProvinceName(p)}. Break it, buy it off or hire it.", ps.Owner);
            ChronicleTag("company", Importance.Minor, new[] { p });
        }
        CampaignVersion++;
        return gold;
    }

    /// <summary>Moves to the richest neighbouring land not yet laid waste (and away from a realm that bought it off).</summary>
    void Wander(Company co)
    {
        int p = co.Location;
        int best = p;
        double bestV = Value(p) * 0.8;
        foreach (int n in Map.Provinces[p].Neighbors)
        {
            if (Map.Provinces[n].Sea) continue;
            double v = Value(n) * (0.9 + 0.2 * Mu.Rng.NextDouble());
            if (v > bestV) { bestV = v; best = n; }
        }
        co.Location = best;

        double Value(int q)
        {
            var qs = State.Provinces[q];
            if (qs.Owner < 0) return 0;
            if (co.BoughtOffBy >= 0 && State.Day < co.BoughtOffUntil && qs.Owner == co.BoughtOffBy) return 0;
            double left = 1 - qs.Devastation;
            double guard = 0;
            foreach (var a in ArmiesAt(q)) guard += a.Men;
            if (guard >= AMR.BreakRatio * co.Men) return 0;
            // Realms at war are where the work and the pickings are.
            double war = qs.Owner >= 0 && AtWarAny(qs.Owner) ? 1.5 : 1;
            return (TotalPop(q) + 1) * left * left * war;
        }
    }

    void MoveCompanyAway(Company co)
    {
        int p = co.Location;
        int best = -1;
        double bestV = -1;
        foreach (int n in Map.Provinces[p].Neighbors)
        {
            if (Map.Provinces[n].Sea) continue;
            int o = State.Provinces[n].Owner;
            double v = (o == co.BoughtOffBy ? 0 : 1) + (o == State.Provinces[p].Owner ? 0 : 0.5) + Mu.Rng.NextDouble() * 0.1;
            if (v > bestV) { bestV = v; best = n; }
        }
        if (best >= 0) co.Location = best;
    }

    /// <summary>A free company looks for pay: the player's realm, at war and within reach, is offered its service now and then.</summary>
    void OfferService(Company co)
    {
        int pc = State.PlayerCountry;
        if (pc < 0 || !State.Countries[pc].Alive || !AtWarAny(pc)) return;
        if (Mu.Requests.Any(r => r.Kind == MusterRequestKind.Offer && r.Subject == co.Id)) return;
        if (co.BoughtOffBy == pc && State.Day < co.BoughtOffUntil) return;
        var (days, _) = CompanyReach(co, pc);
        if (days > AMR.HireReachDays || !Mu.Rng.Chance(0.25)) return;
        RaiseRequest(MusterRequestKind.Offer, pc, co.Id, CompanyPrice(co));
    }

    void Dissolve(Company co, string why)
    {
        if (ArmyById(co.ArmyId) is { } a) RemoveArmy(a);
        CompanyEnds(co); // the ledger (MoneyLedgerBooks.cs): the men scatter with the purse into their market; off, booked as before
        Mu.Companies.Remove(co);
        Mu.Stats.CompaniesDissolved++;
        foreach (var r in Mu.Requests.Where(r => r.Subject == co.Id && r.Kind is MusterRequestKind.Arrears or MusterRequestKind.Offer or MusterRequestKind.ContractEnding).ToList())
            CloseRequest(r, why: $"{co.Name} has broken up");
        MusterVersion++;
    }

    /// <summary>The contract ends: renewed if the employer wants it (the player said so; the AI while at war and able to pay), else released.</summary>
    void CompanyContractEnds(int id, int token)
    {
        var co = CompanyById(id);
        if (co == null || co.Token != token || co.Employer < 0) return;
        int c = co.Employer;
        // Aboard ship (Sea.cs) the contract runs on until they land.
        if (ArmyById(co.ArmyId) is { Fleet: > 0 }) { co.ContractEnds = State.Day + AMR.ExtensionDays / 3; Schedule(co.ContractEnds, EventKind.CompanyContractEnds, co.Id, token); return; }
        bool renew = AsksMuster(c, MusterRequestKind.ContractEnding) ? co.Renew : AiRenewCompany(co);
        if (renew && !TroopsUnpaid(c) && co.MonthsUnpaid == 0)
        {
            Mu.Stats.ContractDaysSum += State.Day - co.Hired;
            Mu.Stats.ContractsEnded++;
            co.Hired = State.Day;
            co.ContractEnds = State.Day + AMR.ContractDays;
            co.Price = CompanyPrice(co);
            co.Contracts++;
            co.Rehired++;
            co.Renew = false;
            co.Token++;
            Schedule(State.Day + 30, EventKind.CompanyPay, co.Id, co.Token);
            Schedule(co.ContractEnds, EventKind.CompanyContractEnds, co.Id, co.Token);
            MusterVersion++;
            return;
        }
        Discharge(co, "its contract has ended");
    }

    /// <summary>Monthly: the player is asked about contracts ending; standing companies join the household; long wars breed companies.</summary>
    void CompaniesMonthly()
    {
        foreach (var co in Mu.Companies.ToList())
        {
            if (co.Employer < 0) continue;
            if (AsksMuster(co.Employer, MusterRequestKind.ContractEnding) && co.ContractEnds - State.Day <= 30 && !co.Renew && RequestsAbout(co.Id, MusterRequestKind.ContractEnding).Count == 0)
                RaiseRequest(MusterRequestKind.ContractEnding, co.Employer, co.Id, co.Price);
            // A company kept for years by a crown with the administration to run it becomes part of its household.
            if (co.ServingSince >= 0 && State.Day - co.ServingSince >= AMR.StandingYears * 365 && AdministrationDepth(co.Employer) >= AMR.StandingMinDepth
                && !AtWarAny(co.Employer) && ArmyById(co.ArmyId) is { } a)
            {
                a.Source = ArmySource.Household;
                a.Establishment = a.Men;
                CM(a.Owner).KeepsHousehold = true;
                a.SourceId = 0;
                a.PayRate = SourceRate(Compositions.Household);
                Mu.Stats.CompaniesStanding++;
                if (IsPlayer(co.Employer)) Post(MessageKind.Good, $"{co.Name}, in our pay for {(State.Day - co.ServingSince) / 365} years, is taken into the household for good.", co.Employer);
                if (co.Hired >= 0) { Mu.Stats.ContractDaysSum += State.Day - co.Hired; Mu.Stats.ContractsEnded++; }
                CompanyEnds(co); // the ledger (MoneyLedgerBooks.cs): the men scatter with the purse into their market; off, booked as before
                Mu.Companies.Remove(co);
                if (Ch(co.Captain) is { Alive: true } cap) { cap.Country = a.Owner; CharacterCountrySet(cap); }
                MusterVersion++;
            }
        }
        // Long wars breed companies: bands of soldiers, deserters and adventurers form in the war zone.
        double scale = -1;
        foreach (var w in State.Wars)
        {
            if (State.Day - w.StartDay < AMR.FormWarMonths * 30 || !Mu.Rng.Chance(AMR.FormChance)) continue;
            int at = -1;
            foreach (var a in State.Armies)
                if (w.Attackers.Contains(a.Owner) || w.Defenders.Contains(a.Owner)) { at = a.Location; if (Mu.Rng.Chance(0.3)) break; }
            if (at < 0) continue;
            if (scale < 0) scale = CompanyScale();
            int from = w.Attacker;
            double men = Math.Min(NewCompanyMen(scale), State.Countries[from].Manpower);
            if (men < AMR.CompanyMinMen * 2) continue;
            State.Countries[from].Manpower -= men;
            NewCompany(at, men, $"soldiers of the {w.Name} who live by war");
        }
    }

    /// <summary>
    /// Hook for disbanding crown troops (Commands.cs): after a long war some of the paid men discharged stay together
    /// as a free company (the routiers after 1360) instead of going home.
    /// </summary>
    void VeteransOnDisband(Army a)
    {
        if (!IsCrownArmy(a)) return;
        var cm = MusterOf(a.Owner);
        double months = cm.WarDays / 30.0;
        if (months < AMR.FormWarMonths / 2) return;
        double men = a.Men * AMR.VeteranShare * Math.Min(1, months / AMR.VeteranWarMonths);
        if (men < AMR.CompanyMinMen * 2) return;
        a.Men -= men;
        NewCompany(a.Location, men, $"men discharged by {CountryName(a.Owner)} who stayed together");
    }

    /// <summary>
    /// The crown's depth of practice in administration (0..1): PracticeDepth(country, "administration") when the
    /// know-how system lands; until then the interim constant in common/armies.
    /// </summary>
    public double AdministrationDepth(int c) => AMR.AdministrationDepthInterim;

    /// <summary>Gold a month an AI crown may keep in companies in peace: its peacetime army budget × its depth in administration.</summary>
    public double StandingAllowance(int c) =>
        AiPeaceBudget(State.Countries[c]) * AMR.StandingBudgetShare * AdministrationDepth(c);

    /// <summary>
    /// The household an AI crown keeps in peace: what its peace budget carries at household wages, after the companies
    /// it keeps; 0 when that is fewer than a household's least men. The start's household is set the same way.
    /// </summary>
    public int AiHouseholdMen(int c)
    {
        double companies = 0;
        foreach (var a in State.Armies) if (a.Owner == c && !a.Removed && a.Source == ArmySource.Company) companies += ArmyPay(a);
        double men = Math.Floor(Math.Max(0, AiPeaceBudget(State.Countries[c]) * AMR.StartHouseholdBudget - companies) / SourceRate(Compositions.Household) * 1000);
        return men < D.MinArmyMen ? 0 : (int)men;
    }

    double AiPeaceBudget(Country c)
    {
        double income = Math.Max(0, c.LastIncome);
        double other = Math.Max(0, c.LastExpenses - ArmyUpkeep(c.Id));
        return Math.Min(Math.Max(0, income - other) * D.AiPeaceArmyShare, D.AiMilitaryShare * income);
    }

    // ------------------------------------------------------------------ the AI's choices (the player's realm decides the same questions in the panel)

    /// <summary>Monthly for an AI crown (Ai.Strategic, before recruiting): companies, contingents' objectives and pay.</summary>
    internal void AiArmies(int c)
    {
        var country = State.Countries[c];
        var cm = CM(c);
        bool war = AtWarAny(c);
        cm.WarDays = war ? cm.WarDays + 30 : Math.Max(0, cm.WarDays - 15);
        if (war)
        {
            double budget = AiMilitaryBudget(country);
            // What the budget leaves after the army's pay and the wages promised to lords still mustering; companies
            // are hired once the lords have been summoned.
            double room = budget - ArmyUpkeep(c) - CommittedWages(c);
            bool summoned = LordsOf(c).Count == 0 || WarsOf(c).All(w => MusterOf(c).Mustered.Contains(w.Id));
            if (summoned && room > 0 && !TroopsUnpaid(c))
            {
                Company? pick = null;
                double pickDays = double.PositiveInfinity;
                foreach (var co in Mu.Companies)
                {
                    if (co.Employer >= 0 || CompanyPrice(co) > room) continue;
                    var (days, p) = CompanyReach(co, c);
                    if (p < 0 || days > AMR.HireReachDays) continue;
                    if (days < pickDays) { pickDays = days; pick = co; }
                }
                if (pick != null) Execute(new HireCompanyCmd(c, pick.Id));
            }
            AiResummon(c);
            AiObjectives(c);
        }
        else
        {
            // In peace: keep what the budget and the administration can carry; release the rest (dearest first).
            var mine = Mu.Companies.Where(x => x.Employer == c).OrderBy(x => x.Id).ToList();
            double allowance = StandingAllowance(c), kept = 0;
            foreach (var co in mine.OrderBy(x => x.Price).ThenBy(x => x.Id))
            {
                if (kept + co.Price <= allowance && co.MonthsUnpaid == 0) { kept += co.Price; continue; }
                if (co.MonthsUnpaid > 0 && country.Treasury >= co.Arrears) Execute(new PayArrearsCmd(c, co.Id));
                Execute(new ReleaseCompanyCmd(c, co.Id));
            }
            // Room left: take a free company nearby into standing pay (better in our pay than ravaging our land).
            if (!TroopsUnpaid(c) && allowance - kept > 0)
            {
                Company? pick = null;
                foreach (var co in Mu.Companies)
                {
                    if (co.Employer >= 0 || CompanyPrice(co) > allowance - kept || CannotHire(c, co) != null) continue;
                    if (pick == null || co.Men > pick.Men) pick = co;
                }
                if (pick != null) Execute(new HireCompanyCmd(c, pick.Id));
            }
        }
        // Free companies laying waste our land: buy them off when the damage is bad and the treasury can bear it.
        // (Most realms have none: the list is copied, for the commands below to change it, only when one is there.)
        if (!Mu.Companies.Exists(co => co.Employer < 0 && co.Location >= 0 && State.Provinces[co.Location].Owner == c
                                       && State.Provinces[co.Location].Devastation >= AMR.AiBuyOffDevastation)) return;
        foreach (var co in Mu.Companies.ToList())
        {
            if (co.Employer >= 0 || co.Location < 0 || State.Provinces[co.Location].Owner != c) continue;
            if (State.Provinces[co.Location].Devastation < AMR.AiBuyOffDevastation) continue;
            if (war && CannotHire(c, co) == null) { Execute(new HireCompanyCmd(c, co.Id)); continue; }
            if (country.Treasury >= 2 * BuyOffPrice(co)) Execute(new BuyOffCompanyCmd(c, co.Id));
        }
    }

    /// <summary>
    /// The AI asks its lords before it declares (the same preview as the player's dialog): a war whose mean backing is
    /// below ai_min_backing is not declared; one they lean against is declared with chance 1 + mean / ai_backing_war_weight.
    /// </summary>
    internal bool AiLordsWillFollow(int c, int target, WarAimKind aim, int[] provinces)
    {
        if (LordsOf(c).Count == 0) return true;
        // The preview on the terms the AI would summon them on (wages if its budget bears them: AiChooseMusterPay).
        var answers = Answers(ProposedView(c, target, aim, provinces, AiWouldPayLords(c)), false);
        double mean = MeanBacking(answers);
        bool go = double.IsNaN(mean) || mean >= 0 || (mean >= AMR.AiMinBacking && Rng.Chance(Math.Clamp(1 + mean / AMR.AiBackingWarWeight, 0, 1)));
        if (go) Mu.Stats.WarsBacked++; else Mu.Stats.WarsPutOff++;
        return go;
    }

    /// <summary>Before its lords are summoned: an AI crown offers wages when a month of them fits its war budget.</summary>
    void AiChooseMusterPay(int c, War w) => CM(c).PayContingents = AiWouldPayLords(c);

    /// <summary>An AI crown offers wages when a month of them (at the usual turnout) fits its war budget.</summary>
    bool AiWouldPayLords(int c)
    {
        double wages = 0;
        foreach (int id in LordsOf(c))
        {
            var l = State.Realm.Lords[id];
            wages += OfferCost(l, ServiceOwed(l)) * AMR.PotentialTurnout;
        }
        var country = State.Countries[c];
        double budget = AiMilitaryBudget(country);
        return !TroopsUnpaid(c) && wages <= Math.Max(0, budget - ArmyUpkeep(c)) * AMR.AiPayContingentsBudget;
    }

    /// <summary>The AI's objective for its contingents: besiege where its main crown army goes; else defend where the enemy is.</summary>
    void AiObjectives(int c)
    {
        Army? host = null;
        foreach (var a in ArmiesOf(c))
            if (IsCrownArmy(a) && (host == null || a.Men > host.Men)) host = a;
        int target = host == null ? -1 : host.Path.Count > 0 ? host.Path[^1] : host.Location;
        ObjectiveKind kind = ObjectiveKind.None;
        if (target >= 0)
        {
            var ps = State.Provinces[target];
            if (ps.Controller >= 0 && ps.Controller != c && AtWar(c, ps.Controller)) kind = ObjectiveKind.Besiege;
            else if (ps.Owner == c) kind = ObjectiveKind.Defend;
        }
        foreach (var k in ContingentsOf(c).ToList())
        {
            if (k.ArmyId < 0 || k.Stance == ContingentStance.GoingHome || k.Rising) continue;
            if (k.Objective == kind && k.ObjectiveProvince == (kind == ObjectiveKind.None ? -1 : target)) continue;
            if (kind == ObjectiveKind.None && k.Objective == ObjectiveKind.None) continue;
            Execute(new SetObjectiveCmd(c, k.ArmyId, kind, kind == ObjectiveKind.None ? -1 : target));
        }
    }

    /// <summary>
    /// The AI keeps a contingent for pay when the budget allows and a siege is well along, or (for up to
    /// ai_retain_days of paid service) while it is winning the war.
    /// </summary>
    bool AiWouldRetain(Contingent k, Army a)
    {
        int c = k.Realm;
        if (TroopsUnpaid(c)) return false;
        if (AiMilitaryBudget(State.Countries[c]) - ArmyUpkeep(c) < ArmyPayIfPaid(a) * (k.Paid ? 0 : 1)) return false;
        var ps = State.Provinces[a.Location];
        if (ps.SiegeBy == c && ps.SiegeRequired > 0 && ps.SiegeProgress >= AMR.AiRetainProgress * ps.SiegeRequired) return k.PaidDays < 2 * AMR.AiRetainDays;
        var w = FindWar(k.War);
        return w != null && k.PaidDays < AMR.AiRetainDays && WarScore(w, c) > 0;
    }

    /// <summary>The AI summons its lords again each campaigning season of a long war, when few of their men are out.</summary>
    void AiResummon(int c)
    {
        var cm = MusterOf(c);
        if (cm.LastSummons >= 0 && State.Day - cm.LastSummons < AMR.AiResummonDays) return;
        if (LordsOf(c).Count == 0) return;
        var capital = State.Countries[c].Capital;
        if (capital >= 0 && WarSeason(capital) < 0.5) return;
        int out1 = ContingentsOf(c).Count(k => k.Stance != ContingentStance.GoingHome);
        if (out1 * 2 >= LordsOf(c).Count) return;
        var w = WarsOf(c).OrderBy(x => x.Id).FirstOrDefault();
        if (w == null) return;
        AiChooseMusterPay(c, w);
        Execute(new SummonLordsCmd(c, w.Id));
    }

    bool AiRenewCompany(Company co)
    {
        int c = co.Employer;
        if (!AtWarAny(c)) return false;
        return AiMilitaryBudget(State.Countries[c]) >= ArmyUpkeep(c) * 0.9;
    }
}
