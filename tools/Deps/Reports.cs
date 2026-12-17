namespace Deps;

public static partial class Reports
{
    public static void WriteAll(Analysis a, string outDir)
    {
        foreach (var kind in new[] { "day" })
            foreach (var s in a.Schedule(kind))
            {
                var n = s.Node;
                Console.WriteLine($"{s.Phase,-6} {s.Name,-22} R={n.TReads.Items().Count(),5} W={n.TWrites.Items().Count(),5} {s.Where}");
            }
    }
}
