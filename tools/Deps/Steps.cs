using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Deps;

/// <summary>One step of the schedule: a statement of Tick, MonthlyUpdate or YearlyUpdate, or a scheduled event's handler.</summary>
public sealed class Step
{
    /// <summary>The profiler's section name (Run("name", ...)), or the method's name for a statement not wrapped in Run.</summary>
    public required string Name;
    /// <summary>day, month, year or event.</summary>
    public required string Phase;
    /// <summary>The method the step runs (for Run(name, M)), or the statement's text.</summary>
    public required string Target;
    public string? Condition;
    public string Comment = "";
    public required string Where;
    public required MethodNode Node;
}

/// <summary>Reads the hand-written schedule out of Simulation.cs.</summary>
public static class StepReader
{
    public static (List<Step> Day, List<Step> Month, List<Step> Year, List<Step> Events, int MonthAt, int YearAt) Read(Effects fx)
    {
        var sim = fx.Cat.SimType;
        IMethodSymbol M(string name) => sim.GetMembers(name).OfType<IMethodSymbol>().First();
        var tick = M("Tick");
        var monthly = M("MonthlyUpdate");
        var yearly = M("YearlyUpdate");
        var dispatch = M("Dispatch");
        var day = new List<Step>();
        var month = Statements(fx, monthly, "month");
        var year = Statements(fx, yearly, "year");
        int monthAt = -1, yearAt = -1;
        foreach (var s in Statements(fx, tick, "day"))
        {
            if (s.Target.Contains("MonthlyUpdate")) { monthAt = day.Count; continue; }
            if (s.Target.Contains("YearlyUpdate")) { yearAt = day.Count; continue; }
            day.Add(s);
        }
        var events = new List<Step>();
        var decl = (MethodDeclarationSyntax)dispatch.DeclaringSyntaxReferences[0].GetSyntax();
        var model = fx.Src.Model(decl.SyntaxTree);
        var sw = decl.DescendantNodes().OfType<SwitchStatementSyntax>().First();
        var swOp = (ISwitchOperation)model.GetOperation(sw)!;
        foreach (var c in swOp.Cases)
        {
            var labels = c.Clauses.OfType<ISingleValueCaseClauseOperation>()
                .Select(cl => cl.Value is IFieldReferenceOperation f ? f.Field.Name
                    : cl.Value is IConversionOperation { Operand: IFieldReferenceOperation fr } ? fr.Field.Name
                    : cl.Value.Syntax.ToString().Replace("EventKind.", ""))
                .ToList();
            if (labels.Count == 0) continue; // default: throws
            string name = string.Join("|", labels);
            var node = fx.Add(dispatch, c, true, "event:" + name);
            string target = string.Join(" ", c.Body.Select(b => b.Syntax.ToString().Trim()))
                .Replace("\n", " ").Replace("\r", "");
            events.Add(new Step
            {
                Name = name, Phase = "event", Target = target.Length > 160 ? target[..160] + "…" : target,
                Where = SimSource.LineOf(c.Syntax.GetLocation()), Node = node,
            });
        }
        return (day, month, year, events, monthAt, yearAt);
    }

    static List<Step> Statements(Effects fx, IMethodSymbol m, string phase)
    {
        var decl = (MethodDeclarationSyntax)m.DeclaringSyntaxReferences[0].GetSyntax();
        var model = fx.Src.Model(decl.SyntaxTree);
        var res = new List<Step>();
        foreach (var st in decl.Body!.Statements)
        {
            if (st is LocalDeclarationStatementSyntax) continue; // var date = Date;
            var op = model.GetOperation(st);
            if (op == null) continue;
            string? cond = null;
            StatementSyntax inner = st;
            if (st is IfStatementSyntax ifs)
            {
                cond = ifs.Condition.ToString();
                inner = ifs.Statement;
            }
            string text = inner.ToString().Trim();
            string name, target;
            var inv = inner.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().FirstOrDefault();
            if (inv != null && inv.Expression.ToString() == "Run" && inv.ArgumentList.Arguments.Count == 2)
            {
                name = inv.ArgumentList.Arguments[0].Expression is LiteralExpressionSyntax lit ? lit.Token.ValueText : inv.ArgumentList.Arguments[0].ToString();
                target = inv.ArgumentList.Arguments[1].ToString();
            }
            else if (inv != null)
            {
                target = inv.Expression.ToString();
                name = target;
            }
            else
            {
                target = text.TrimEnd(';');
                name = target == "State.Day++" ? "calendar" : target;
            }
            string comment = string.Join(" ", st.GetTrailingTrivia().Concat(st.GetLastToken().TrailingTrivia)
                .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)).Select(t => t.ToString().TrimStart('/', ' ')).Distinct());
            var node = fx.Add(m, op, true, $"step:{phase}:{name}");
            res.Add(new Step
            {
                Name = name, Phase = phase, Target = target, Condition = cond, Comment = comment,
                Where = SimSource.LineOf(st.GetLocation()), Node = node,
            });
        }
        return res;
    }
}
