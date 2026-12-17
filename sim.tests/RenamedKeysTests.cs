using Sim.Data;

namespace Sim.Tests;

/// <summary>
/// Keys of the data renamed, still read under their old name from a mod for one version (PersonsData.OldKeys): the
/// persons' ties switch, ties_enabled, is now person_ties_enabled, apart from the realm's realm_ties_enabled.
/// </summary>
[Collection("world")]
public class RenamedKeysTests
{
    readonly WorldFixture w;
    public RenamedKeysTests(WorldFixture w) => this.w = w;

    /// <summary>The persons' rules with one more file merged last (GameData.Load throws on a data error, such as an unknown key).</summary>
    PersonsRules Persons(string json) => GameData.Load(PersonsTests.WithPersons(w.Source, json)).Persons;

    [Fact]
    public void PersonsTiesSwitchIsReadUnderItsNewAndItsOldKey()
    {
        Assert.True(w.Data.Persons.TiesEnabled); // the base data sets person_ties_enabled
        Assert.False(Persons("{ \"person_ties_enabled\": false }").TiesEnabled);
        Assert.False(Persons("{ \"ties_enabled\": false }").TiesEnabled); // an older mod
        Assert.True(Persons("{ \"ties_enabled\": false, \"person_ties_enabled\": true }").TiesEnabled); // both: the new key wins
        Assert.False(w.Data.Defines.RealmTiesEnabled); // the realm's switch is another key, untouched
    }
}
