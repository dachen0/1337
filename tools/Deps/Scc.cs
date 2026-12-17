namespace Deps;

/// <summary>Strongly connected components (Tarjan, iterative) of a graph given by adjacency lists.</summary>
public static class Scc
{
    public static List<List<int>> Of(int n, Func<int, IEnumerable<int>> next)
    {
        var index = new int[n]; Array.Fill(index, -1);
        var low = new int[n];
        var onStack = new bool[n];
        var stack = new Stack<int>();
        var res = new List<List<int>>();
        int counter = 0;
        var work = new Stack<(int V, IEnumerator<int> It)>();
        for (int s = 0; s < n; s++)
        {
            if (index[s] >= 0) continue;
            index[s] = low[s] = counter++; stack.Push(s); onStack[s] = true;
            work.Push((s, next(s).GetEnumerator()));
            while (work.Count > 0)
            {
                var (v, it) = work.Peek();
                if (it.MoveNext())
                {
                    int w = it.Current;
                    if (index[w] < 0)
                    {
                        index[w] = low[w] = counter++; stack.Push(w); onStack[w] = true;
                        work.Push((w, next(w).GetEnumerator()));
                    }
                    else if (onStack[w]) low[v] = Math.Min(low[v], index[w]);
                }
                else
                {
                    work.Pop();
                    if (work.Count > 0) { var u = work.Peek().V; low[u] = Math.Min(low[u], low[v]); }
                    if (low[v] == index[v])
                    {
                        var comp = new List<int>();
                        int w;
                        do { w = stack.Pop(); onStack[w] = false; comp.Add(w); } while (w != v);
                        res.Add(comp);
                    }
                }
            }
        }
        return res;
    }
}
