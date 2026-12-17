using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sim.Data;

/// <summary>
/// Rules of contested successions, depositions and wars for the throne (docs/design/succession_wars.md), from
/// common/succession/*.json (merged by top-level key, so a mod can override one rule). Claims and the lords' leanings
/// are in points; shares are 0..1 of the lords' weight; chances are monthly unless named yearly.
/// </summary>
public sealed class SuccessionWarRules
{
    public bool Enabled = true;

    // ---------------------------------------------------------------- claims (points, roughly 0..100)
    public double HeirByLaw = 40, SecondInLine = 25, LineStep = 0.6;
    public double RoyalBlood = 20, RoyalBloodStep = 0.7;
    public double ThroughWomanMalePreference = -10, ThroughWomanAgnatic = -25;
    public double AWoman = -15, QueenPrecedent = 5;
    public double MinorPerYear = -2;
    public double LeaderPerPoint = 1;
    public double MadOrIll = -20;
    public double Crowned = 25, ReignPerYear = 1, ReignCap = 15;
    public double Usurper = -20, UsurperYears = 20;
    public double DeposedKing = 10, SwornHeir = 15, LostContest = 5, InheritedClaim = 5;
    public double RulesOther = -15, Foreign = -10;
    /// <summary>Recorded claims fade: this many years after they began they no longer count (a dead claim).</summary>
    public double ClaimFadeYears = 40;
    public int MaxCandidates = 6;

    // ---------------------------------------------------------------- contests
    /// <summary>The heir by law succeeds unopposed if he leads every rival by this and no rival has rival_backing.</summary>
    public double ContestMargin = 20;
    public double RivalBacking = 0.15;
    /// <summary>A candidate with this share of the lords' weight is accepted.</summary>
    public double ContestAccept = 0.65;
    /// <summary>Below acceptance, a runner-up with this share who is adult (or has an adult champion) goes to war.</summary>
    public double ContestWar = 0.25;
    /// <summary>The lords decide once the news has reached the farthest great lord and this many days more (within min..max).</summary>
    public int DecideExtraDays = 14, DecideMinDays = 30, DecideMaxDays = 90;

    // ---------------------------------------------------------------- the lords' choice
    public double ClaimHonourBase = 0.5;
    public double LineLoyalty = 0.3;
    public double Kinsman = 15, OwnHouse = 100, Borders = 10;
    public double Promise = 10;
    public double Bandwagon = 30;
    public int BandwagonRounds = 3;
    public double MinorOrWomanSuitsAmbitious = 10;
    public double WaitMargin = 5;
    public double GrievanceWeight = 0.5;
    public double HouseMemoryWeight = 1;
    /// <summary>A house's memory of a candidate's house this strong either way commits its lord (he does not follow the bandwagon).</summary>
    public double CommitMemory = 10;
    /// <summary>An anointed king's hold on lords sworn to him, × (1 + the lord's honour); not for a provisional heir.</summary>
    public double Fealty = 25;

    // ---------------------------------------------------------------- usurpation and deposition
    public double ClaimantMinClaim = 30;
    public double RiseShare = 0.35, RiseShareForeign = 0.25;
    public double RiseRate = 0.05;
    public double DeposeShare = 0.7;
    /// <summary>An edge rises for independence only with its leader's seat this many messenger days from the crown's nearest seat (half for another people).</summary>
    public double EdgeDays = 14;
    /// <summary>...and holding less than this share of the realm's land: a rising of most of the realm is the realm.</summary>
    public double EdgeMaxShare = 0.4;
    /// <summary>A foreign ruler backs a claimant at this much will (dislike of the crown, kinship) or more.</summary>
    public double BackerMin = 20;
    /// <summary>A claimant who is the ruler's kinsman: this much more will to back him.</summary>
    public double BackerKin = 30;
    /// <summary>A candidate backed by a foreign ruler: the lords lean to him by this much (troops and gold behind him).</summary>
    public double ForeignBacking = 10;
    /// <summary>Deposition without a war needs a weakness at least this bad (a minor, madness, captivity, defeat, a usurper's title).</summary>
    public double DeposeWeakness = -10;
    /// <summary>Monthly chance that lords so set against a weak king act together (1327, 1399).</summary>
    public double DeposeRate = 0.04;
    /// <summary>Years after an accession before a claimant tests the new king (his party is still in arms around him).</summary>
    public double SettleYears = 2;
    public double VulnerableMinor = -15, VulnerableMad = -25, VulnerableIll = -10, VulnerableCaptive = -30;
    public double VulnerableDefeated = -10, VulnerableUsurper = -10, VulnerableNoSon = -5;
    public double DefeatedYears = 3;
    /// <summary>Each deposition in the realm's past makes the next thinkable: the hazard × this (Usurper: 1.8).</summary>
    public double DepositionPrecedent = 1.8;
    /// <summary>A ruler with an adult son: a claimant's chance of rising is multiplied by this.</summary>
    public double SonMultiplier = 0.2;
    /// <summary>Months between a realm's claimant checks (staggered by realm).</summary>
    public int ThinkMonths = 1;

    // ---------------------------------------------------------------- the deposed
    public double DeposedPrison = 0.6, DeposedKilled = 0.1;
    public double CaptiveHazard = 0.1, CaptiveHazardPressed = 0.6;
    public double MinorThreatMultiplier = 4;

    // ---------------------------------------------------------------- risings: aims and demands
    /// <summary>Rebels with this share of the realm's strength (crown and every lord) rise for the crown.</summary>
    public double CrownAimShare = 0.5;
    /// <summary>A claimant with at least this claim who stands with the rebels makes theirs a rising for the crown.</summary>
    public double RisingClaimantClaim = 30;
    /// <summary>For independence, only lords within this many days of the leader's seat rise with it.</summary>
    public double EdgeJoinDays = 10;
    public int DemandAnswerDays = 30;
    /// <summary>AI crown's weighing of a demand (points): yield when the value is positive.</summary>
    public double YieldOdds = 60, YieldLibertiesCost = 10, YieldCouncilCost = 25, YieldCrownCost = 60, YieldIndependenceCost = 40;
    public double YieldBold = -10, YieldTimid = 10;
    /// <summary>Redress won: a memory, a charter that keeps the lords quiet for a generation, the ruler's standing.</summary>
    public double RedressMemory = 15, RedressLoyalty = 20, RedressYears = 25, RedressStanding = 10;
    public int CouncilYears = 5;
    public double CouncilLoyalty = 10;

    // ---------------------------------------------------------------- wars for the throne
    public double ThroneMaxYears = 8;
    public double ThroneWinScore = 40;
    public double ThroneVictoryLords = 0.7;
    public int CompromiseMonths = 24;
    public double CompromiseScore = 10;
    public double BackerChance = 0.02;

    // ---------------------------------------------------------------- aftermath
    public double ExecutionChance = 0.25;
    public double RestoreChanceSecure = 0.1, RestoreChanceInsecure = 0.03;
    public double HouseMemoryHalfLifeYears = 30;
    public double MemoryExecuted = -25, MemoryFoughtFor = 10, MemoryDeposed = -25;
    public int PrecedentCount = 2;

    // ---------------------------------------------------------------- regency politics
    public double RegencyAlienation = 0.02;
    public double RegencyShutOut = -2;
    public double RegentMajority = 0.5;
    public double SecureCostMonths = 6;
}

/// <summary>Loading and validation of the succession rules.</summary>
public static class SuccessionData
{
    public static SuccessionWarRules LoadRules(IDataSource src, List<string> errors)
    {
        var merged = new JsonObject();
        foreach (var file in src.List("common/succession", ".json"))
        {
            try
            {
                if (JsonNode.Parse(src.ReadText(file), documentOptions: Json.Doc) is not JsonObject obj)
                {
                    errors.Add($"{src.Origin(file)}: expected a JSON object");
                    continue;
                }
                foreach (var kv in obj) merged[kv.Key] = kv.Value?.DeepClone();
            }
            catch (JsonException e) { errors.Add($"{src.Origin(file)}: {e.Message}"); }
        }
        try { return merged.Deserialize<SuccessionWarRules>(Json.Data) ?? new SuccessionWarRules(); }
        catch (JsonException e) { errors.Add($"common/succession: {e.Message}"); return new SuccessionWarRules(); }
    }

    public static void Validate(GameData g, List<string> errors)
    {
        var r = g.Succession;
        const string at = "common/succession";
        void Share(string what, double v) { if (!(v >= 0 && v <= 1)) errors.Add($"{at}: {what} must be between 0 and 1 (got {v})"); }
        Share("contest_accept", r.ContestAccept);
        Share("contest_war", r.ContestWar);
        Share("rival_backing", r.RivalBacking);
        Share("rise_share", r.RiseShare);
        Share("depose_share", r.DeposeShare);
        Share("depose_rate", r.DeposeRate);
        if (r.SettleYears < 0) errors.Add($"{at}: settle_years must not be negative");
        Share("crown_aim_share", r.CrownAimShare);
        Share("deposed_prison", r.DeposedPrison);
        Share("deposed_killed", r.DeposedKilled);
        Share("regent_majority", r.RegentMajority);
        if (r.ContestWar > r.ContestAccept) errors.Add($"{at}: contest_war must not exceed contest_accept");
        if (r.RiseShare > r.DeposeShare) errors.Add($"{at}: rise_share must not exceed depose_share");
        if (r.MaxCandidates < 2 || r.MaxCandidates > 12) errors.Add($"{at}: max_candidates must be 2..12");
        if (r.BandwagonRounds < 1 || r.BandwagonRounds > 10) errors.Add($"{at}: bandwagon_rounds must be 1..10");
        if (r.DecideMinDays < 0 || r.DecideMaxDays < r.DecideMinDays) errors.Add($"{at}: decide_min_days..decide_max_days is not a range");
        if (r.ThinkMonths < 1) errors.Add($"{at}: think_months must be at least 1");
        if (r.HouseMemoryHalfLifeYears <= 0 || r.ClaimFadeYears <= 0 || r.RedressYears <= 0) errors.Add($"{at}: half-lives and fades must be positive");
    }
}
