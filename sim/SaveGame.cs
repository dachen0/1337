using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sim.Data;
using Sim.State;

namespace Sim;

/// <summary>Save files are the serialised <see cref="GameState"/> plus a small header.</summary>
public static class SaveGame
{
    /// <summary>
    /// Version of the save format. Bump it whenever the saved state changes shape (new or renamed fields, new
    /// event kinds): saves of any other version are refused on load instead of running on with missing data.
    /// 1: the MVP. 2: characters, houses, the event queue, epidemics, harvests and campaigning. 3: the chronicle
    /// and ledger. 4: crown finance (loans, lenders, coinage). 5: wars with sides and aims, and the diplomacy state
    /// (alliances, guarantees, homage, tribute, claims, grievances, calls to arms, fears). 6: markets and trade.
    /// 7: the realm (lords, holdings, grip, loyalty, risings; characters who left the record).
    /// 8: opening claims are their own record (province claims), no longer cessions dated the day before the start;
    /// also the fields added since 7 that default safely (the realm's business, climate over time, succession,
    /// arrears). A format-7 save still loads: its opening claims are moved on load (ProvinceClaims.cs).
    /// 9: persons (careers, aptitude, knowledge, ties), saved when on; also the fields added since 8 that default
    /// safely (wages, assemblies, court commitments). Format-7 and format-8 saves still load: persons begin on the
    /// day of loading, every living character getting a record at once (Persons.cs).
    /// 10: know-how (practices and their depth by place) and armies by source (musters, companies, an army's
    /// source and pay). Older saves still load: know-how begins on the day of loading from the 1337 depths, and
    /// armies by source begin with the armies the save has, without the households and companies a new game starts
    /// with (Musters.cs).
    /// 11: money (coin by market, mints, mines and bullion in hand: Money.cs) and settlement (land stocks by
    /// province, villages: Settlement.cs), each saved when on. Older saves still load: money begins on the day of
    /// loading with the opening stock each market's trade calls for; settlement stays off in them, since its land
    /// stocks are measured against the holdings of the start day and begin only with a new game.
    /// 12: the structures (each realm's four pressures and the means they are judged against, its interim
    /// institutions, the provinces' land pressure, rulers' temperaments: Structures.cs). Older saves still load: the
    /// structures start from the loaded state as a new game starts them (Pressures.cs, MigrateStructures). The number
    /// rises so that older code refuses such a save, which it would otherwise read with every temperament at zero.
    /// 13: disease round two: the epidemics' own random stream (EpidemicState.Own), written when the round is on.
    /// Older saves still load and start that stream on their first day. The number rises so that older code refuses
    /// such a save: it would drop the stream unseen and draw the epidemics from the shared one.
    /// 14: frontiers stage 1 (GameState.Frontiers: foundings under way and posts, written from the first founding;
    /// claims of possession with no holder). Older saves still load. The number rises so that older code refuses
    /// such a save instead of dropping the posts and their pay unseen.
    /// 15: disease by road (a new queued event, DiseaseCaravan: a party on the road that arrives after its days).
    /// Older saves still load. The number rises so that older code refuses a save with such an event waiting.
    /// 16: disease, town and country (Outbreak.Split, the sick of each part, and DiseaseState.TownImmune, written from
    /// the first outbreak). Older saves still load; an outbreak under way in one runs on as one pool until it ends.
    /// 17: a disease's carrier (DiseaseState.CarrierTown and CarrierCountry, written from the first carried outbreak;
    /// OutbreakSplit.Carried and the infected carriers of each part). Older saves still load; an outbreak under way in
    /// one is not carried and runs on as it began.
    /// 18: raised once for a set of systems merged on 17 December, each behind a switch that is off: ended ties and
    /// lineage (TiesState's log of ended ties, the lineage keys), the town record (GameState.Urban), merchants, firms
    /// and guilds (the ledger's Firm, FirmSeat, Guild and GuildTown; WealthState.Firms, Guilds and GuildSeed), the
    /// carried disease's window and seeds (OutbreakSplit.TownF and CountryF), the uses of grain beyond bread
    /// (ProductionState.GrainOther) and the family's moves between classes. Older saves still load: each of these is
    /// absent or empty in them and is made at first use. The number rises so that older code refuses a save that
    /// carries any of them instead of dropping it unseen.
    /// </summary>
    public const int FormatVersion = 18;

    /// <summary>The oldest format this build still reads, migrating it on load.</summary>
    public const int OldestReadableVersion = 7;

    public sealed class Header
    {
        public string Game = "project1337";
        public int Version = FormatVersion;
        public string Date = "";
        public string Player = "";
        public List<string> Mods = new();
        /// <summary>The world the game was played on: a folder id under worlds/ ("earth"), or "default" for the
        /// fictional world. Null in saves made before worlds were recorded. Not part of the state (or its hash).</summary>
        public string? World;
    }

    public const string DefaultWorld = "default";

    public sealed class SaveFile
    {
        public Header Header = new();
        public GameState State = new();
    }

    static SaveFile FileOf(Simulation sim) => new()
    {
        Header = new Header
        {
            Date = sim.Date.ToString(),
            Player = sim.State.PlayerCountry >= 0 ? sim.C(sim.State.PlayerCountry).Name : "Observer",
            Mods = sim.State.Mods.ToList(),
            World = sim.Data.WorldId ?? DefaultWorld,
        },
        State = sim.State,
    };

    // System.Text.Json refuses NaN and infinity: say so instead of a bare serializer error.
    static InvalidOperationException NotFinite(ArgumentException e) =>
        new("The game cannot be saved: a number in its state is not finite (NaN or infinity). " + e.Message, e);

    public static string Serialize(Simulation sim)
    {
        var file = FileOf(sim);
        try { return JsonSerializer.Serialize(file, Json.Save); }
        catch (ArgumentException e) { throw NotFinite(e); }
    }

    /// <summary>
    /// Writes the save straight to the file (the same bytes as <see cref="Serialize"/> in UTF-8, without the whole text in
    /// memory first: a year on the globe is over 100 MB of it), through a temporary file moved into place.
    /// </summary>
    public static void Save(Simulation sim, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var tmp = path + ".tmp";
        var file = FileOf(sim);
        try
        {
            using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
                JsonSerializer.Serialize(stream, file, Json.Save);
        }
        catch (Exception e)
        {
            try { File.Delete(tmp); } catch (IOException) { }
            if (e is ArgumentException a) throw NotFinite(a);
            throw;
        }
        File.Move(tmp, path, overwrite: true);
    }

    public static Header ReadHeader(string path)
    {
        using var stream = File.OpenRead(path);
        using var doc = JsonDocument.Parse(stream);
        return doc.RootElement.GetProperty("Header").Deserialize<Header>(Json.Save) ?? new Header();
    }

    /// <summary>Restores a game. Warnings describe mismatches (different mods or map) that may break it.</summary>
    public static Simulation Load(GameData data, string json, out List<string> warnings) =>
        Restore(data, JsonSerializer.Deserialize<SaveFile>(json, Json.Save), out warnings);

    /// <summary>
    /// <see cref="Load(GameData, string, out List{string})"/> from a save file, read as it is parsed (not first into one
    /// string).
    /// </summary>
    public static Simulation LoadFile(GameData data, string path, out List<string> warnings)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        return Restore(data, JsonSerializer.Deserialize<SaveFile>(stream, Json.Save), out warnings);
    }

    static Simulation Restore(GameData data, SaveFile? file, out List<string> warnings)
    {
        warnings = new List<string>();
        if (file == null) throw new InvalidDataException("Empty save file");
        var st = file.State;
        int version = file.Header.Version != FormatVersion ? file.Header.Version : st.Version;
        if (version < OldestReadableVersion || version > FormatVersion || st.Version < OldestReadableVersion || st.Version > FormatVersion)
            throw new InvalidDataException(Math.Min(version, st.Version) < OldestReadableVersion
                ? $"This save is from an older version of the game (save format {version}; this version reads format {FormatVersion}) and cannot be loaded."
                : $"This save is from a newer version of the game (save format {version}; this version reads format {FormatVersion}) and cannot be loaded.");
        string loaded = data.WorldId ?? DefaultWorld;
        if (file.Header.World is { Length: > 0 } made && made != loaded)
            throw new InvalidDataException($"This save was made on the world '{made}' but the world '{loaded}' is loaded; load that world first.");
        if (st.Provinces.Length != data.Map.Count)
            throw new InvalidDataException($"Save has {st.Provinces.Length} provinces but the loaded map has {data.Map.Count}; it was made with a different map.");
        foreach (var e in st.Events.Heap)
            if (e.Kind == EventKind.None || !Enum.IsDefined(e.Kind))
                throw new InvalidDataException($"The save holds a scheduled event this version does not know ({e}); it is damaged or from another version.");
        if (st.MapHash != data.Map.Hash && st.MapHash != data.Map.FileHash) warnings.Add("The map bitmap has changed since this game was saved.");
        if (!st.Mods.SequenceEqual(data.ModIds))
            warnings.Add($"Saved with mods [{string.Join(", ", st.Mods)}], now running [{string.Join(", ", data.ModIds)}].");
        var sim = new Simulation(data, st);
        sim.MigrateStartClaims(); // older saves: opening claims written as cessions become recorded claims (ProvinceClaims.cs)
        sim.MigrateStructures(); // saves from before the structures: pressures and institutions start from the loaded state (Pressures.cs)
        sim.MigrateKnownWorld(); // saves from before the known world, or made with it off: it starts from the loaded state (KnownWorldOrders.cs)
        st.Version = FormatVersion; // an older save is a game of this format from here on
        return sim;
    }

    /// <summary>Hash of the complete state, used by determinism tests.</summary>
    public static string StateHash(GameState state)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(state, Json.Save);
        return Convert.ToHexString(SHA256.HashData(bytes))[..16];
    }
}
