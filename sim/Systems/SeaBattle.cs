using Sim.State;

namespace Sim;

/// <summary>
/// Naval battle (docs/design/sea.md): hostile fleets in one zone meet by chance (higher in small zones and straits,
/// and when one side seeks battle); the fight is a boarding action decided in a day. The loser loses most of the ships
/// engaged, mostly captured; the winner's losses are small. No dependency on the land battle code.
/// </summary>
public sealed partial class Simulation
{
    readonly Dictionary<int, List<Fleet>> fleetsByZone = new();

    /// <summary>Daily: in each zone holding fleets of countries at war, a chance they meet.</summary>
    void Contacts()
    {
        fleetsByZone.Clear();
        foreach (var f in Sea.Fleets)
        {
            if (f.Removed) continue;
            if (!fleetsByZone.TryGetValue(f.Location, out var l)) fleetsByZone[f.Location] = l = new List<Fleet>();
            l.Add(f);
        }
        foreach (var (zp, list) in fleetsByZone.OrderBy(kv => kv.Key))
        {
            if (list.Count < 2) continue;
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (a.Removed) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    var b = list[j];
                    if (b.Removed || a.Removed || !AtWar(a.Owner, b.Owner)) continue;
                    if (FleetHulls(a) == 0 || FleetHulls(b) == 0) continue;
                    // A fleet in port fights only if the enemy comes in after it (blockaders seeking battle).
                    if ((a.Port >= 0 && !Seeks(b)) || (b.Port >= 0 && !Seeks(a)) || (a.Port >= 0 && b.Port >= 0)) continue;
                    if (Rng.Chance(ContactChance(zp, a, b))) NavalBattle(zp, a, b);
                }
            }
        }
    }

    bool Seeks(Fleet f) => f.Stance is FleetStance.Patrol or FleetStance.Blockade;

    /// <summary>Daily chance two hostile fleets in the zone meet: base × the zone's smallness × a strait × one side seeking battle
    /// × near a port or a landing × a weaker fleet keeping away.</summary>
    public double ContactChance(int zoneProvince, Fleet a, Fleet b)
    {
        EnsureSea();
        int z = zoneOf[zoneProvince];
        double c = D.ContactChance * zoneSize[z];
        if (zoneStrait[z]) c *= D.ContactStrait;
        if (Seeks(a) || Seeks(b)) c *= D.ContactSeek;
        // Near a port (one of them is coming in or out, or landing an army) they find each other more easily.
        if (a.Port >= 0 || b.Port >= 0 || a.Landing >= 0 || b.Landing >= 0) c *= 2;
        // A weaker fleet that is not looking for a fight keeps out of the way of one that is.
        if ((Seeks(a) && !Seeks(b) && FleetStrength(b) < FleetStrength(a)) || (Seeks(b) && !Seeks(a) && FleetStrength(a) < FleetStrength(b)))
            c *= D.ContactEvade;
        return Math.Clamp(c, 0, 0.9);
    }

    internal void NavalBattle(int zoneProvince, Fleet a, Fleet b)
    {
        double sa = FleetStrength(a) * Rng.Range(0.7, 1.3) * (a.Port >= 0 ? 1.2 : 1);
        double sb = FleetStrength(b) * Rng.Range(0.7, 1.3) * (b.Port >= 0 ? 1.2 : 1);
        if (sa <= 0 && sb <= 0) return;
        double margin = (sa - sb) / Math.Max(1, Math.Max(sa, sb));
        var rec = new SeaLog.NavalBattle { Day = State.Day, Zone = zoneProvince, What = $"{a.Stance}/{a.Plan} against {b.Stance}/{b.Plan}" };
        int ha = FleetHulls(a), hb = FleetHulls(b);
        if (Math.Abs(margin) < D.NavalDrawMargin)
        {
            // A day's fighting, nothing decided: both lose a few ships and draw off.
            rec.Draw = true;
            rec.Winner = a.Owner; rec.Loser = b.Owner; rec.WinnerHulls = ha; rec.LoserHulls = hb;
            rec.WinnerLost = LoseShips(a, Rng.Range(0, 2 * D.NavalWinnerLoss), null, 0);
            rec.LoserLost = LoseShips(b, Rng.Range(0, 2 * D.NavalWinnerLoss), null, 0);
            a.Morale *= 0.8; b.Morale *= 0.8;
            SeaLog.Battles.Add(rec);
            Sea.Record.NavalBattles++;
            string t = $"Sea fight in the {ProvinceName(zoneProvince)}: the {a.Name} ({CountryName(a.Owner)}) and the {b.Name} " +
                       $"({CountryName(b.Owner)}) fought until dark without result.";
            Post(MessageKind.War, t, a.Owner, b.Owner);
            ChronicleTag("naval_battle", Importance.Minor, new[] { zoneProvince });
            return;
        }
        var (win, lose) = margin > 0 ? (a, b) : (b, a);
        double m = Math.Abs(margin);
        int wh = FleetHulls(win), lh = FleetHulls(lose);
        double lossShare = Math.Clamp(D.NavalLoserBase + D.NavalLoserMargin * m, D.NavalLoserBase, 1);
        double menBefore = EmbarkedMen(lose);
        double prizesBefore = PrizeHulls(win);
        double lost = LoseShips(lose, lossShare, win, D.NavalCaptured);
        double captured = PrizeHulls(win) - prizesBefore;
        double winLost = LoseShips(win, Rng.Range(0, 2 * D.NavalWinnerLoss), null, 0);
        if (!lose.Removed) { lose.Morale *= 0.5; RunForPort(lose); }
        win.Morale = Math.Min(1, win.Morale * 1.1 + 0.05);
        double menLost = menBefore - (lose.Removed ? 0 : EmbarkedMen(lose));
        rec.Winner = win.Owner; rec.Loser = lose.Owner; rec.WinnerHulls = wh; rec.LoserHulls = lh;
        rec.WinnerLost = winLost; rec.LoserLost = lost; rec.Captured = captured; rec.MenLost = menLost;
        SeaLog.Battles.Add(rec);
        Sea.Record.NavalBattles++;
        var war = WarBetween(win.Owner, lose.Owner);
        if (war != null)
        {
            double gain = Math.Clamp((lost * 60 + menLost) / 1000.0 * D.BattleScorePerThousand, 1, D.MaxBattleScoreGain);
            war.BattleScore += SideOf(war, win.Owner) > 0 ? gain : -gain;
            war.BattleScore = Math.Clamp(war.BattleScore, -D.MaxBattleScore, D.MaxBattleScore);
        }
        string text = $"Battle in the {ProvinceName(zoneProvince)}: the {win.Name} ({CountryName(win.Owner)}, {wh} ships) beat the {lose.Name} " +
                      $"({CountryName(lose.Owner)}, {lh} ships): {lost:N0} of theirs lost, {captured:N0} taken" +
                      (menLost >= 1 ? $", {menLost:N0} soldiers aboard lost" : "") + $"; {winLost:N0} of ours lost.";
        Post(MessageKind.War, text, win.Owner, lose.Owner);
        ChronicleTag("naval_battle", lost >= 30 || menLost >= 3000 ? Importance.Major : Importance.Notable, new[] { zoneProvince });
        FleetVersion++;
    }

    double PrizeHulls(Fleet f)
    {
        double h = 0;
        foreach (var l in f.Lots) if (l.Source == ShipSource.Prize) h += l.Hulls;
        return h;
    }

    /// <summary>
    /// Takes <paramref name="share"/> of the fleet's hulls lot by lot; <paramref name="captured"/> of them go to the
    /// captor as prizes (crewed from its own seamen), the rest sink. Soldiers aboard lost ships are killed or taken.
    /// Returns hulls lost.
    /// </summary>
    double LoseShips(Fleet f, double share, Fleet? captor, double captured)
    {
        if (share <= 0) return 0;
        double cap = FleetCapacity(f);
        int lost = 0;
        foreach (var l in f.Lots)
        {
            if (!Ready(l)) continue;
            int n = StochasticRound(l.Hulls * Math.Min(1, share));
            if (n <= 0) continue;
            var k = KindOf(l);
            double tonsBefore = l.Tons;
            var (tons, men) = TakeHulls(l, n, true);
            lost += n;
            if (captor == null) continue;
            int taken = StochasticRound(n * captured);
            if (taken <= 0) continue;
            double tonsTaken = tons * taken / n;
            captor.Lots.Add(new ShipLot
            {
                Kind = l.Kind, Source = ShipSource.Prize, From = -1, Hulls = taken, Tons = tonsTaken,
                Mariners = taken * (k?.Crew ?? 0) * 0.5 + tonsTaken / D.TonsPerMariner * 0.5, Marines = 0,
                Since = State.Day, Arrives = State.Day,
            });
            Sea.Record.TonsCaptured += tonsTaken;
        }
        if (lost > 0)
        {
            double share2 = cap > 0 ? 1 - FleetCapacity(f) / cap : 0;
            // Soldiers on the ships lost: naval_men_killed of them die, naval_men_taken are taken; the rest swim or are picked up.
            LoseAboard(f, share2, D.NavalMenKilled + D.NavalMenTaken);
            AfterLotsChanged(f);
            foreach (var a in ArmiesAboard(f)) a.Morale *= 0.7;
        }
        return lost;
    }

    /// <summary>A beaten fleet makes for the nearest friendly port.</summary>
    void RunForPort(Fleet f)
    {
        if (f.Removed || f.Landing >= 0) return;
        int home = NearestOwnPort(f.Owner, f.Location);
        if (home < 0) return;
        if (f.Stance is FleetStance.Blockade or FleetStance.Raid) { f.Stance = FleetStance.Transport; f.Target = -1; }
        SetCourse(f, home);
    }
}
