namespace Sim.Data;

/// <summary>Start situation: history/setup.json. Ids refer to provinces.json and the common/ registries.</summary>
public sealed class ScenarioDef
{
    public string StartDate = "1337.1.1";
    public List<CountrySetup> Countries = new();
    public List<ProvinceSetup> Provinces = new();
}

public sealed class CountrySetup
{
    public string Tag = "";
    public string Name = "";
    public string Color = "#808080";
    public int Capital = -1;
    public string Culture = "";
    public string Religion = "";
    public double Treasury = 50;
    public double Aggressiveness = 1;
    public double Builder = 1;
    public List<int> Provinces = new();
    public List<ArmySetup> Armies = new();
}

public sealed class ArmySetup
{
    public int Location;
    public int Regiments = 1;
}

public sealed class ProvinceSetup
{
    public int Id;
    public List<PopSetup> Pops = new();
    public List<string> Buildings = new();
}

public sealed class PopSetup
{
    public string Class = "";
    public string Culture = "";
    public string Religion = "";
    /// <summary>Thousands of people.</summary>
    public double Size;
}
