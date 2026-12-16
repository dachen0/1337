using Godot;
using Sim;
using Sim.State;

namespace Game;

/// <summary>The last five messages for the player, bottom left.</summary>
public partial class MessageLog : PanelContainer
{
    VBoxContainer list = null!;
    int seenSerial = -1;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.KeepSize, 8);
        GrowVertical = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Pass;
        list = Ui.Column(1);
        list.CustomMinimumSize = new Vector2(440, 0);
        AddChild(list);
    }

    public void Refresh()
    {
        var sim = Main.I.Sim;
        if (sim.MessageSerial == seenSerial) return;
        seenSerial = sim.MessageSerial;
        Ui.Clear(list);
        int player = Main.I.Player;
        var shown = sim.Messages
            .Where(m => player >= 0 ? m.Countries.Contains(player) || m.Kind == MessageKind.Major : m.Kind is MessageKind.Major or MessageKind.Peace or MessageKind.War)
            .TakeLast(5).ToList();
        if (shown.Count == 0) list.AddChild(Ui.Text("No news yet.", 13, Ui.Dim));
        foreach (var m in shown)
        {
            var color = m.Kind switch
            {
                MessageKind.Good or MessageKind.Peace => Ui.Good,
                MessageKind.Bad => Ui.Bad,
                MessageKind.War => new Color(0.98f, 0.66f, 0.45f),
                MessageKind.Major => Ui.Gold,
                _ => Ui.TextColor,
            };
            var line = Ui.Text($"{new Date(m.Day).ToShort()}  {m.Text}", 12, color, m.Text);
            line.CustomMinimumSize = new Vector2(440, 0);
            line.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            list.AddChild(line);
        }
        ResetSize();
    }
}
