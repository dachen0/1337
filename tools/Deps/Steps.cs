using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Deps;

/// <summary>One step of the schedule (a line of <c>Simulation.Steps</c>, or the calendar), or a scheduled event's handler.</summary>
public sealed class Step
{
    /// <summary>The step's name (the profiler's section), or the event kind for a handler.</summary>
    public required string Name;
    /// <summary>day, month, year or event.</summary>
    public required string Phase;
    /// <summary>What the step runs: the text of its delegate.</summary>
    public required string Target;
    /// <summary>The module the schedule says the step belongs to.</summary>
    public string Module = "";
    public string? Condition;
    public string Comment = "";
    public required string Where;
    public required MethodNode Node;
}

/// <summary>
/// Reads the schedule out of the sim's source: the calendar (<c>State.Day++</c> in <c>Tick</c>), the table of steps
/// (<c>Simulation.Steps</c>, sim/Schedule.cs) in its order, and the table of handlers (<c>Simulation.Handlers</c>). Each
/// entry becomes a node whose body is the entry itself, so the step's delegate and its condition are both its access.
/// A call through a table's delegate (the dispatch of events, the tick's loop) reaches every entry of that table.
/// </summary>
public static class StepReader
{
    public static (List<Step> Table, List<Step> Events) Read(Effects fx)
    {
        var sim = fx.Cat.SimType;
        var tick = sim.GetMembers("Tick").OfType<IMethodSymbol>().First();
        var tdecl = (MethodDeclarationSyntax)tick.DeclaringSyntaxReferences[0].GetSyntax();
        var inc = tdecl.Body!.Statements.OfType<ExpressionStatementSyntax>().First(st => st.Expression.ToString() == "State.Day++");
        var table = new List<Step>
        {
            new()
            {
                Name = "calendar", Phase = "day", Target = "State.Day++", Module = "Core", Where = SimSource.LineOf(inc.GetLocation()),
                Node = fx.Add(tick, fx.Src.Model(inc.SyntaxTree).GetOperation(inc)!, true, "step:day:calendar"),
            },
        };
        var (stepsField, steps) = Entries(fx, sim, "Steps");
        foreach (var oc in steps)
        {
            string name = Const(oc, "Name");
            string phase = Arg(oc, "Phase") is IFieldReferenceOperation f ? f.Field.Name.ToLowerInvariant() : "?";
            table.Add(new Step
            {
                Name = name, Phase = phase, Module = Const(oc, "Module"), Target = Text(Arg(oc, "Run")),
                Condition = Arg(oc, "When") is { } w && w.ConstantValue is not { HasValue: true, Value: null } ? Text(w) : null,
                Comment = Comment(oc.Syntax), Where = SimSource.LineOf(oc.Syntax.GetLocation()),
                Node = fx.Add(stepsField, oc, true, $"step:{phase}:{name}"),
            });
        }
        var (handlersField, handlers) = Entries(fx, sim, "Handlers");
        var events = new List<Step>();
        foreach (var oc in handlers)
        {
            string kind = Arg(oc, "Kind") is IFieldReferenceOperation f ? f.Field.Name : Text(Arg(oc, "Kind"));
            events.Add(new Step
            {
                Name = kind, Phase = "event", Module = Const(oc, "Module"), Target = Text(Arg(oc, "Run")),
                Comment = Comment(oc.Syntax), Where = SimSource.LineOf(oc.Syntax.GetLocation()),
                Node = fx.Add(handlersField, oc, true, "event:" + kind),
            });
        }
        // The tables' delegates: a call through Step.Run or Step.When reaches the steps, through Handler.Run the handlers.
        var stepType = ((IArrayTypeSymbol)stepsField.Type).ElementType;
        var handlerType = ((IArrayTypeSymbol)handlersField.Type).ElementType;
        var stepNodes = table.Skip(1).Select(s => s.Node.Id).ToList();
        foreach (var m in new[] { "Run", "When" })
            fx.DelegateMembers[stepType.GetMembers(m).Single()] = stepNodes;
        fx.DelegateMembers[handlerType.GetMembers("Run").Single()] = events.Select(s => s.Node.Id).ToList();
        return (table, events);
    }

    static (IFieldSymbol Field, List<IObjectCreationOperation> Entries) Entries(Effects fx, INamedTypeSymbol sim, string name)
    {
        var field = sim.GetMembers(name).OfType<IFieldSymbol>().First();
        var vd = (VariableDeclaratorSyntax)field.DeclaringSyntaxReferences[0].GetSyntax();
        var init = (IFieldInitializerOperation)fx.Src.Model(vd.SyntaxTree).GetOperation(vd.Initializer!)!;
        var array = (IArrayCreationOperation)init.Value;
        var res = new List<IObjectCreationOperation>();
        foreach (var e in array.Initializer!.ElementValues)
        {
            var v = e;
            while (v is IConversionOperation c) v = c.Operand;
            res.Add((IObjectCreationOperation)v);
        }
        return (field, res);
    }

    static IOperation? Arg(IObjectCreationOperation oc, string param)
    {
        var a = oc.Arguments.FirstOrDefault(x => x.Parameter?.Name == param);
        if (a == null || a.ArgumentKind == ArgumentKind.DefaultValue) return null;
        var v = a.Value;
        while (v is IConversionOperation c && c.IsImplicit) v = c.Operand;
        return v;
    }

    static string Const(IObjectCreationOperation oc, string param) =>
        Arg(oc, param)?.ConstantValue is { HasValue: true, Value: string s } ? s : "";

    static string Text(IOperation? op)
    {
        if (op == null) return "";
        var syn = op.Syntax;
        if (syn is LambdaExpressionSyntax l) syn = l.Body;
        return syn.ToString().Replace("\n", " ").Replace("\r", "");
    }

    /// <summary>The comment at the end of an entry's line (after its comma).</summary>
    static string Comment(SyntaxNode entry)
    {
        var comma = entry.GetLastToken().GetNextToken();
        return string.Join(" ", entry.GetTrailingTrivia().Concat(comma.TrailingTrivia)
            .Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)).Select(t => t.ToString().TrimStart('/', ' ')).Distinct());
    }
}
