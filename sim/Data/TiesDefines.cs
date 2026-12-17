namespace Sim.Data;

/// <summary>
/// Ties between rulers (docs/design/orders.md §1, v1 item 1; sim/Systems/Ties*.cs). Values and sources:
/// data/common/defines/07_ties.json.
/// </summary>
public sealed partial class Defines
{
    /// <summary>
    /// Off: homage and tribute work as before (Relations.cs), nothing is saved for ties and every game hashes as before.
    /// On: homage and tribute become ties with a grade, a due weighed against the subject's sum, renewal at deaths, a
    /// peace's terms and a rebel's tributary settlement as ties, ties on peoples without a state, and the founding
    /// account's receipts from a people as what a tie yields.
    /// </summary>
    public bool RealmTiesEnabled = false;
    /// <summary>Courier days at which a tie's reach is a half: r = 1 / (1 + (d / d½)²).</summary>
    public double TieHalfDays = 25;
    /// <summary>Courier days beyond which no search goes (reach there is under 0.03).</summary>
    public double TieMaxDays = 150;
    /// <summary>Fear: the share of the subject's income a year that a punitive campaign at full pull would cost it.</summary>
    public double TiePunishRate = 0.5;
    /// <summary>The overlord's free strength over the subject's at which fear is full.</summary>
    public double TieFullStrength = 1.5;
    /// <summary>The share of an overlord's strength free for a punitive campaign while it is at war.</summary>
    public double TieWarFree = 0.5;
    /// <summary>Pull of a new ruler (first years, until half his tied people have renewed) and of a contested one.</summary>
    public double TieNewRulerFactor = 0.5, TieContestedFactor = 0.25;
    public double TieNewRulerYears = 3;
    /// <summary>Share of a new ruler's tied people who must have renewed before his pull is whole.</summary>
    public double TieRenewedShare = 0.5;
    /// <summary>Name: the share of income a usurper's, a minor's or a contested ruler's recognition is worth, from an
    /// overlord of at least this standing.</summary>
    public double TieNameShare = 0.1, TieNameStanding = 25;
    /// <summary>What a Service subject's following the overlord to war costs it, as a share of its income a year.</summary>
    public double TieServiceCost = 0.05;
    /// <summary>A Gifts tie's gift as a share of the tie's due, and the overlord's counter-gift as a share of the gift.</summary>
    public double TieGiftsShare = 0.25, TieReturnShare = 0.5;
    /// <summary>The share of the subject's sum an overlord asks when it sets a due (a people's tie, a rebel's settlement).</summary>
    public double TieAskShare = 0.8;
    /// <summary>Standing gained on a tie's making and lost on its lapse: this × the grade's weight × ln(1 + people / 100k).</summary>
    public double TieStanding = 2;
    public double TieGradeWeightGifts = 1, TieGradeWeightTribute = 2, TieGradeWeightService = 3;
    /// <summary>Months from a ruler's death to the renewal of his ties.</summary>
    public int TieRenewMonths = 6;
    /// <summary>The overlord's grievance at a lapse (justifies a war while it holds), and its years.</summary>
    public double TieLapseGrievance = -25;
    public int TieLapseYears = 10;
    /// <summary>An overlord punishes a refusal (or insists on the old grade at a renewal) only with pull above this and
    /// courier days below these, and when these years of the due exceed these months of war.</summary>
    public double TiePunishPull = 0.3, TiePunishDays = 40, TiePunishDueYears = 10, TiePunishWarMonths = 12;
    /// <summary>Lords' loyalty while their king pays tribute to another: a tie, and a tie to another faith.</summary>
    public double TieLoyalty = -3, TieLoyaltyFaith = -8;
    /// <summary>A people without a state: the share of its output its headmen could hand over (its "income"), and the
    /// share of its people who could fight.</summary>
    public double TiePeopleIncomeShare = 0.1, TiePeopleMenShare = 0.05;
    /// <summary>A court asks no tie worth less than this, gold a year.</summary>
    public double TieMinDue = 0.5;
    /// <summary>Payers in kind send at most this share of the good's stock in their market; the rest is paid in coin.</summary>
    public double TieKindStockMax = 0.5;
    /// <summary>The log's read-out (TieOutlookFor) widens its pool until at least this many ties in it have ended.</summary>
    public int TieOutlookMinEnded = 5;
    /// <summary>Refusal at an opening (TiesRefusal.cs): busy overlords free only what their wars leave, openings open the
    /// subject's question at the next due, a rival's cover lowers the fear, punishment when the overlord is free.</summary>
    public bool TieOpeningsEnabled = true;
    /// <summary>The new-ruler rule's "until he wins a battle": a ruler in his first years who has won a battle has his full pull.</summary>
    public bool TieBattleClause = true;
}
