using Sim.Scheduling;
using Sim.State;
using static Sim.Scheduling.Phase;

namespace Sim;

// The schedule (docs/design/architecture.md, C.2): every step of the game's day and every scheduled event's handler,
// as data. A step is one line, in the place where it runs; the list's order is the order of play.
//
// To add a step: one line in Steps where it runs. To add a handler: one line in Handlers. Then `deps lock` and
// `deps declare` (tools/Deps) record its access in docs/design/architecture_graph/access.json and ScheduleAccess.cs,
// and the start-up checks (Scheduling/Plan.cs) say which reads of later steps' modules it must declare as lags.
public sealed partial class Simulation
{
    /// <summary>
    /// The steps in the order they run. On an ordinary day the Day steps run; on the first of a month the Month steps
    /// run where they stand in the list (after the day's disease, before the AI); on the first of a year the Year steps
    /// run after the month's. <c>When</c> is read as the step's turn comes; <c>After</c> and <c>Before</c> name steps
    /// whose order to this one is meant, and are checked at start.
    /// </summary>
    public static readonly Step[] Steps =
    {
        new("technique", Day, "Technique", s => s.DailyTechnique()),
        new("construction", Day, "Economy", s => s.DailyConstruction()),
        new("movement", Day, "Military", s => s.MoveArmies()),
        new("fleets", Day, "Sea", s => s.DailyFleets(), When: s => s.SeaOn), // the sea (SeaFleets.cs): sailing, storms, landings, raids, command, naval battle
        new("battles", Day, "Military", s => s.ProcessBattles()),
        new("sieges", Day, "Military", s => s.ProcessSieges()),
        new("army_recovery", Day, "Military", s => s.DailyArmyRecovery()),
        new("campaign", Day, "Military", s => s.DailyCampaign()),
        new("realm_sync", Day, "Realm", s => s.DailyRealm()),
        new("events", Day, "Core", s => s.RunDueEvents()), // the handlers below, in the queue's order
        new("disease", Day, "Disease", s => s.DailyDisease()),
        new("markets", Month, "Markets", s => s.MonthlyMarkets(), Before: "harvest"), // before the harvest: food arriving this month is eaten this month
        new("money", Month, "Money", s => s.MonthlyMoney(), After: "markets"), // right after the markets: settles their trade, moves coin and price levels
        new("towns", Month, "Urban", s => s.MonthlyUrban(), When: s => s.UrbanOn, Before: "harvest"), // towns (Urban.cs): the year's record (January) and the states' grain flows, before the harvest eats them
        new("climate_year_ended", Month, "Climate", s => s.Climate.EndOfYear(), Before: "harvest"), // the climate's record of the food year just ended (ClimateRecords.cs): runs of failed harvests, before its step; starts the climate in a game begun without it
        new("climate", Month, "Climate", s => s.Climate.Advance(), After: "climate_year_ended", Before: "harvest"), // the year's climate (Climate.cs), before the harvest rolls its weather: the physics, a source
        new("climate_records", Month, "Climate", s => s.Climate.Records(), After: "climate", Before: "harvest"), // the climate's records of the new year (ClimateRecords.cs): regions, floods, veils, frosts, the ledger
        new("harvest", Month, "Harvest", s => s.MonthlyHarvest()),
        new("wages", Month, "Wages", s => s.MonthlyWages()), // wages (Wages.cs): land factor, rents and serfdom (January), migration
        new("settlement", Month, "Settlement", s => s.MonthlySettlement(), After: "harvest"), // settlement (Settlement.cs): land stocks after the harvest (September)
        new("production", Month, "Production", s => s.MonthlyProduction(), After: "settlement"), // production (Production.cs): sowing, health and the water's moves, after settlement
        new("monthly_population", Month, "Economy", s => s.MonthlyPopulation()),
        new("assemblies", Month, "Assemblies", s => s.MonthlyAssemblies(), Before: "monthly_economy"), // grants collected this month count in this month's income (Assemblies.cs)
        new("monthly_economy", Month, "Economy", s => s.MonthlyEconomy()),
        new("finance", Month, "Finance", s => s.MonthlyFinance()),
        new("wealth", Month, "Wealth", s => s.MonthlyWealth()), // wealth W1 (Wealth.cs): the bands' sales and purchases, tithe, loans, land (January)
        new("sea", Month, "Sea", s => s.MonthlySea(), When: s => s.SeaOn), // the sea (Sea.cs): ports' shipping, piracy, galleys' pay
        new("reinforce", Month, "Military", s => s.ReinforceArmies()),
        new("stray_control", Month, "Military", s => s.FixStrayControl()),
        new("characters", Month, "Characters", s => s.MonthlyCharacters()),
        new("diplomacy", Month, "Diplomacy", s => s.MonthlyDiplomacy()),
        new("armies_monthly", Month, "Armies", s => s.ArmiesMonthly(), When: s => s.ArmiesOn),
        new("succession", Month, "Succession", s => s.MonthlySuccession()),
        new("persons", Month, "Persons", s => s.MonthlyPersons()), // persons (PersonsCareer.cs): careers from the positions held; nothing reads them
        new("family", Year, "Family", s => s.YearlyFamily()), // family (Family.cs): ages, marriage, the year's births and deaths (its marriages close with the old year)
        new("chronicle", Year, "Chronicle", s => s.YearlyChronicle()),
        new("yearly_population", Year, "Economy", s => s.YearlyPopulation()),
        new("structures", Year, "Structures", s => s.YearlyStructures()),
        new("prune_characters", Year, "Characters", s => s.PruneCharacters()),
        new("known_world", Year, "KnownWorld", s => s.YearlyKnownWorld(), When: s => s.KnownWorldOn), // the known world (KnownWorld.cs): contact, talk, loss
        new("ai", Day, "Ai", s => s.Ai.DailyUpdate()),
        new("armies", Day, "Armies", s => s.ArmiesDaily(), When: s => s.ArmiesOn), // armies by source (Musters.cs): summons, contingents' decisions
        new("dead_armies", Day, "Military", s => s.RemoveDeadArmies()),
        new("business", Day, "Business", s => s.DailyBusiness(), After: "ai armies dead_armies"), // last: the realm's business sees the day's outcome (Business.cs)
        new("war_stakes", Day, "WarMotives", s => s.WarShadowDay(), When: s => s.D.WarStakesShadow, After: "business"), // after the last system: war motives in shadow (WarStakes.cs)
    };

    /// <summary>The handler of each kind of scheduled event, run by the events step in the queue's order (day, then sequence).</summary>
    public static readonly Handler[] Handlers =
    {
        new(EventKind.CharacterYearly, "Characters", (s, e) => s.OnCharacterYearly(e.A)),
        new(EventKind.CharacterDeath, "Characters", (s, e) => s.OnCharacterDeathEvent(e.A, (DeathCause)e.B)),
        new(EventKind.CharacterBirth, "Characters", (s, e) => s.OnCharacterBirth(e.A, e.B)),
        new(EventKind.DiseaseIntroduction, "Disease", (s, e) => s.OnDiseaseIntroduction(e)),
        new(EventKind.DiseaseVoyage, "Disease", (s, e) => s.OnDiseaseVoyage(e)),
        new(EventKind.DiseaseCaravan, "Disease", (s, e) => s.OnDiseaseCaravan(e)),
        new(EventKind.MastersArrive, "Technique", (s, e) => s.OnMastersArrive(e)),
        new(EventKind.BusinessArrives, "Business", (s, e) => s.OnBusinessArrives(e.A)),
        new(EventKind.BusinessLapses, "Business", (s, e) => s.OnBusinessLapses(e.A)),
        new(EventKind.BusinessDecides, "Business", (s, e) => s.OnBusinessDecides(e.A)),
        new(EventKind.LordThink, "Realm", (s, e) => s.LordThinkTimed(e.A)),
        new(EventKind.GripRecompute, "Realm", (s, e) => s.RealmMonthTimed(e.A)),
        new(EventKind.ContingentServiceEnds, "Armies", (s, e) => s.ContingentServiceEnds(e.A, e.B)),
        new(EventKind.CompanyPay, "Armies", (s, e) => s.CompanyMonth(e.A, e.B)),
        new(EventKind.ContingentArrives, "Armies", (s, e) => s.ContingentArrives(e.A)),
        new(EventKind.CompanyContractEnds, "Armies", (s, e) => s.CompanyContractEnds(e.A, e.B)),
        new(EventKind.AssemblyOpens, "Assemblies", (s, e) => s.OnAssemblyOpens(e.A)),
        new(EventKind.AssemblyDecides, "Assemblies", (s, e) => s.OnAssemblyDecides(e.A)),
        new(EventKind.ContestDecides, "Succession", (s, e) => s.OnContestDecides(e.A)),
        new(EventKind.MissionLapses, "Court", (s, e) => s.OnMissionLapses(e.A)),
        new(EventKind.FoundingDone, "Frontiers", (s, e) => s.OnFoundingDone(e.A)), // frontiers (Founding.cs)
        new(EventKind.PostPay, "Frontiers", (s, e) => s.OnPostPay(e.A)),
        new(EventKind.TieDue, "Ties", (s, e) => s.OnTieDue(e.A, e.B)), // ties between rulers (Ties.cs)
        new(EventKind.TieRenew, "Ties", (s, e) => s.OnTieRenew(e.A, e.B)),
    };

    /// <summary>The steps of each kind of day and the handler of each kind of event, built and checked once, before the first tick.</summary>
    static readonly Lazy<Plan> plan = new(() => Plan.Build(Steps, Handlers, Declared.Steps));

    /// <summary>The schedule's plan; building it runs the start-up checks, and throws if one fails.</summary>
    public static Plan SchedulePlan => plan.Value;

    /// <summary>Advances the game by one day: the steps of the day, in the order of <see cref="Steps"/>.</summary>
    public void Tick()
    {
        var p = plan.Value;
        State.Day++;
        var date = Date;
        var steps = date.IsFirstOfYear ? p.Year : date.IsFirstOfMonth ? p.Month : p.Day;
        foreach (var s in steps)
        {
            if (s.When != null && !s.When(this)) continue;
            if (Profiler == null) { s.Run(this); continue; }
            long t = System.Diagnostics.Stopwatch.GetTimestamp();
            s.Run(this);
            Profiler(s.Name, System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds);
        }
    }

    /// <summary>Routes an event to the handler of its kind (<see cref="Handlers"/>).</summary>
    void Dispatch(in ScheduledEvent e)
    {
        var byKind = plan.Value.ByKind;
        int k = (int)e.Kind;
        var h = k >= 0 && k < byKind.Length ? byKind[k] : null;
        if (h == null) throw new InvalidOperationException($"No handler for scheduled event {e}");
        h.Run(this, e);
    }

    /// <summary>A lord's decisions, timed by realm for the profiler (EventKind.LordThink).</summary>
    void LordThinkTimed(int lord)
    {
        if (Profiler != null) ProfileCountry = lord >= 0 && lord < State.Realm.Lords.Count ? State.Realm.Lords[lord].Realm : -1;
        RunTimed("realm_lords", lord, OnLordThink);
        ProfileCountry = -1;
    }

    /// <summary>A crown's month, timed by realm for the profiler (EventKind.GripRecompute).</summary>
    void RealmMonthTimed(int country)
    {
        if (Profiler != null) ProfileCountry = country;
        RunTimed("realm_crowns", country, OnRealmMonth);
        ProfileCountry = -1;
    }
}
