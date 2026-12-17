using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>
/// Conquest prospects, stage 2 (docs/design/conquest_shadow.md "Stage 2"): with armies by source on, "can it be taken"
/// reads the forces that would actually come, as <see cref="ForcesFor"/> counts them (BusinessArmies.cs), and the money
/// that would pay them from the balances that hold it: the household and the arrayed men the crown pays now, the men
/// its war budget would array beyond them, the lords' answers to a summons for this war (their backing, their term of
/// service, the days to muster), the free companies within reach that the budget's room would hire, and the treasury,
/// the willing lenders, and the lords' chests (scutage from those who owe too few men to raise).
///
/// The lords' answers are asked as <c>Answer</c> asks them, on a war view built here from strengths computed fresh
/// (<see cref="FieldStrength"/>): <c>ProposedView</c> reads <c>Strength</c> and the expected allies, which are cached for
/// the day, and a forecast must not be the first to fill such a cache (ProspectForecast.cs).
/// </summary>
public sealed partial class Simulation
{
    /// <summary>
    /// Fills the forces and their means on <paramref name="pr"/>'s take answer. Returns the men to be newly raised (at
    /// recruits' morale) and the men the other side can newly raise (for the relief).
    /// </summary>
    (double NewMen, double TheirNewMen) ProspectForcesBySource(ConquestProspect pr, List<int> ours, List<int> theirs)
    {
        var t = pr.Take;
        int c = pr.Taker, n = pr.Target;
        var country = State.Countries[c];
        const string Q = "take";

        // Men now, by source.
        foreach (var a in State.Armies)
        {
            if (a.Owner != c || a.Removed) continue;
            t.FieldMen += a.Men;
            t.Regiments += a.Regiments;
            switch (a.Source)
            {
                case ArmySource.Household: t.Household += a.Men; break;
                case ArmySource.Crown: t.Arrayed += a.Men; break;
                case ArmySource.Lord: t.ContingentsOut += a.Men; break;
                case ArmySource.Company: t.CompaniesKept += a.Men; break;
            }
        }
        pr.Fact(Q, $"Our men now: household {t.Household:N0}, arrayed {t.Arrayed:N0}, lords' contingents in the field {t.ContingentsOut:N0}, companies in our pay {t.CompaniesKept:N0}", t.FieldMen, FactSource.Own);

        // The lords' answers to a summons for this war, on the terms the crown would offer (wages if its budget bears them).
        bool paid = IsPlayer(c) ? MusterOf(c).PayContingents : AiWouldPayLords(c);
        t.LordsPaid = paid;
        double oursStrength = FieldStrength(c), theirsStrength = FieldStrength(n);
        foreach (int x in ours.Skip(1)) oursStrength += FieldStrength(x);
        foreach (int x in theirs.Skip(1)) theirsStrength += FieldStrength(x);
        var view = new WarView
        {
            Realm = c, Enemies = new[] { n }, Defending = false, Justified = IsJustified(c, n, pr.Aim, pr.Objective), Aim = pr.Aim,
            AimProvinces = pr.Objective, Paid = paid, Ours = oursStrength, Theirs = theirsStrength,
        };
        double scutage = 0, chests = 0, musterDays = 0;
        foreach (int id in LordsOf(c).OrderBy(x => x))
        {
            var l = State.Realm.Lords[id];
            var ans = Answer(l, view, false);
            if (ans.Serving) continue;
            t.LordsAsked++;
            if (ans.Refuses) { t.LordsRefusing++; continue; }
            if (ans.Scutage)
            {
                t.LordsScutage++;
                double fee = Math.Min(ans.Men * SourceRate(Compositions.Levy) / 1000 * RealmType(c).LevyServiceDays / 30.0, Math.Max(0, l.Treasury));
                scutage += fee;
                chests += Math.Max(0, l.Treasury);
                continue;
            }
            if (ans.Men < AMR.ContingentMinMen) continue;
            t.LordsComing++;
            t.LordsMen += ans.Men;
            chests += Math.Max(0, l.Treasury);
            musterDays = Math.Max(musterDays, ans.Days);
        }
        t.LordsMusterDays = musterDays;
        t.TermDays = paid ? AMR.PaidTermDays : RealmType(c).LevyServiceDays;
        t.ScutageGold = scutage;
        t.LordsChests = chests;
        if (t.LordsAsked > 0)
            pr.Fact(Q, $"Our lords summoned {(paid ? "with wages" : "without wages")}: {t.LordsComing} would come with {t.LordsMen:N0} men (the last mustered in {musterDays:F0} days), "
                       + $"{t.LordsScutage} would pay scutage instead ({scutage:F0} gold from their chests), {t.LordsRefusing} would refuse; they serve {t.TermDays:F0} days "
                       + $"({(paid ? "the paid term" : $"the {RealmType(c).Name} custom")}) and go home unless kept for pay",
                t.LordsMen, FactSource.Rule);

        // What the war budget leaves after the army's pay and the lords' wages: men arrayed, then companies within reach.
        double budget = AiMilitaryBudget(country, atWar: true);
        double wages = paid ? t.LordsMen * SourceRate(Compositions.Retinue) / 1000 : 0;
        double room = Math.Max(0, budget - ArmyUpkeep(c) - CommittedWages(c) - wages);
        double coMen = 0, coPrice = 0;
        foreach (var co in Mu.Companies.Where(x => x.Employer < 0).OrderBy(x => CompanyReach(x, c).Days).ThenBy(x => x.Id))
        {
            var (days, p) = CompanyReach(co, c);
            double price = CompanyPrice(co);
            if (p < 0 || days > AMR.HireReachDays || coPrice + price > room) continue;
            coMen += co.Men;
            coPrice += price;
        }
        t.HiredMen = coMen;
        t.HiredPrice = coPrice;
        // The array is paid from the treasury as it is raised (Ai.Recruit): by the room left, the levy pool and the food.
        double arrayRate = SourceRate(Compositions.Arrayed);
        double underArms = t.FieldMen + t.LordsMen + coMen;
        double arrayMore = Math.Max(0, (room - coPrice) / Math.Max(1e-9, arrayRate) * 1000);
        arrayMore = Math.Min(arrayMore, Math.Max(0, country.Manpower));
        arrayMore = Math.Min(arrayMore, Math.Max(0, RealmSupply(c) - underArms));
        arrayMore = Math.Min(arrayMore, Math.Max(0, (country.Treasury - 5) / D.RegimentCost * D.RegimentSize));
        t.ArrayMore = arrayMore;
        t.NewRegiments = (int)Math.Floor(arrayMore / D.RegimentSize);
        t.ForcesCost = arrayMore * arrayRate / 1000 + wages + coPrice;
        pr.Fact(Q, $"The war budget ({budget:F1} gold a month) less the army's pay ({ArmyUpkeep(c):F1}){(wages > 0 ? $" and the lords' wages ({wages:F1})" : "")}: "
                   + $"{coMen:N0} men of free companies within reach for {coPrice:F1} a month, and {arrayMore:N0} more men arrayed (levy pool {country.Manpower:N0}, food, recruits paid in cash)",
            arrayMore + coMen, FactSource.Rule);
        t.MusterMen = t.FieldMen + t.LordsMen + coMen + arrayMore;

        // The means that would pay them, by who holds the gold: the treasury, willing lenders, the lords' chests.
        t.Credit = Math.Max(0, Math.Min(CreditAvailable(c, D.AiMaxBorrowRate), D.AiMaxDebtYears * 12 * Math.Max(1, country.LastIncome) - TotalDebt(c)));
        pr.Fact(Q, $"Gold to pay them: the treasury {country.Treasury:F0}, willing lenders up to {t.Credit:F0} at the AI's prudent rate, scutage {scutage:F0} from the lords' chests "
                   + $"({chests:F0} in the chests of the lords who would come or pay); the forces to come cost {t.ForcesCost:F1} a month",
            country.Treasury + t.Credit + scutage, FactSource.Own);

        foreach (int x in ours.Skip(1))
        {
            double men = ArmyMen(x);
            t.AllyMen += men;
            pr.Fact(Q, $"{CountryName(x)} would be called to our side ({men:N0} men under arms): whether it answers is not forecast", men, FactSource.NotModelled);
        }

        // The other side, from its true state (a later stage reads these from reports): what it has under arms and the
        // men it would array and summon beyond them (FieldStrength's sources, without morale).
        double theirMen = ArmyMen(n);
        t.EnemyFieldMen = theirMen;
        double theirArray = ArrayableMen(n, theirMen), theirLords = LordsPotential(n);
        t.EnemyMusterMen = theirMen + theirArray + theirLords;
        pr.Fact(Q, $"{CountryName(n)}: {theirMen:N0} men under arms; its war budget would array {theirArray:N0} more and its lords send about {theirLords:N0}",
            t.EnemyMusterMen, FactSource.TrueState);
        foreach (int x in theirs.Skip(1))
        {
            double men = ArmyMen(x);
            t.EnemyAllyMen += men;
            pr.Fact(Q, $"{CountryName(x)} would be called to their side ({men:N0} men under arms)", men, FactSource.TrueState);
        }
        // Strength as the AI's raid rule reads it (Strength: FieldStrength, computed fresh here).
        t.OurStrength = FieldStrength(c);
        t.TheirStrength = FieldStrength(n);
        t.ReserveShareOfStrength = 0;
        return (arrayMore, theirArray + theirLords);
    }
}
