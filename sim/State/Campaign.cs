namespace Sim.State;

/// <summary>How an army behaves on campaign (docs/design/campaigning.md).</summary>
public enum ArmyStance
{
    /// <summary>March, fight and besiege; forage only for food.</summary>
    Normal = 0,
    /// <summary>Chevauchée: move slowly, burn and plunder hostile land, live well off it.</summary>
    Raid = 1,
}
