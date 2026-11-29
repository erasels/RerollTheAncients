using Godot;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Shows the rerolled ancient's complaint on the left edge of the screen.</summary>
internal partial class AncientComplaint : Control
{
    private const float Width = 520;
    private const double Stagger = 0.15;
    private const double SlideTime = 0.4;
    private const double HoldTime = 10;
    private NRelicInventory _relics = null!;
    private Control? _lastPlayerRow;
    private IRunState _run = null!;
    private EventRoom _room = null!;
    private readonly List<VBoxContainer> _lines = [];
    private double _elapsed;

    internal static void ShowAfterReroll(AncientEventModel departed, EventRoom room)
    {
        if (NRun.Instance?.GlobalUi is not { } ui)
            return;

        // Use the shared complaint if the ancient doesn't have one of its own.
        var prefix = $"REROLL_THE_ANCIENTS.{departed.Id.Entry}.complain.";
        var ancientName = departed.Title.GetFormattedText();

        bool HasSet(int index)
        {
            return LocString.Exists("events", $"{prefix}{index}-0.ancient")
                   || LocString.Exists("events", $"{prefix}{index}-0.char");
        }

        if (!HasSet(0)) 
            prefix = "REROLL_THE_ANCIENTS.DEFAULT.complain.";
        var count = 0;
        while (HasSet(count))
            count++;
        if (count == 0)
            return;

        // Pick a complaint without incrementing important RNG.
        var variant = Random.Shared.Next(count);
        var panel = new AncientComplaint
        {
            _relics = ui.RelicInventory, _run = departed.Owner!.RunState, _room = room,
            MouseFilter = MouseFilterEnum.Ignore
        };
        var players = ui.MultiplayerPlayerContainer;
        if (panel._run.Players.Count > 1 && players.GetChildCount() > 0)
            panel._lastPlayerRow = players.GetChild<Control>(-1);
        ui.RelicInventory.AddSibling(panel);

        // Read the lines in order, each line belongs to the ancient or current char.
        for (var i = 0;; i++)
        {
            var key = $"{prefix}{variant}-{i}";
            var ancientText = LocString.GetIfExists("events", key + ".ancient");
            var text = ancientText ?? LocString.GetIfExists("events", key + ".char");
            if (text == null)
                break;

            // Supply ancient localized name in case people want to use it in text.
            text.Add("Ancient", ancientName);
            var line = NAncientDialogueLine.Create(new AncientDialogueLine("")
            {
                LineText = text,
                Speaker = ancientText != null ? AncientDialogueSpeaker.Ancient : AncientDialogueSpeaker.Character
            }, departed, departed.Owner!.Character);

            // Wrap the normal ancient dialogue to fit below the relics.
            line.CustomMinimumSize = new Vector2(Width, 0);
            var bubble = line.GetNode<Control>("%DialogueContainer");
            bubble.CustomMinimumSize = Vector2.Zero;
            bubble.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            // Give the text a wrap width before Godot measures the height of the bubble.
            line.GetNode<Control>("%Text").CustomMinimumSize = new Vector2(Width - 152, 0);
            var row = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.Size = new Vector2(Width, 0);
            panel.AddChild(row);
            row.AddChild(line);
            line.SetSpeakerIconVisible();
            line.SetTransparency(1);
            panel._lines.Add(row);

            // Prevent these from taking focus.
            line.FocusMode = FocusModeEnum.None;
            line.MouseFilter = MouseFilterEnum.Ignore;
            foreach (var child in line.FindChildren("*", "Control", true, false).OfType<Control>())
                child.MouseFilter = MouseFilterEnum.Ignore;
        }

        panel._Process(0);
    }

    // Keep the complaint below the relics in solo or below the last player in multiplayer.
    public override void _Process(double delta)
    {
        _elapsed += delta;
        if (_run.CurrentRoom != _room || _elapsed >= (_lines.Count - 1) * Stagger + SlideTime * 2 + HoldTime)
        {
            QueueFree();
            return;
        }

        // Solo placement: Jank workaround to show below the relics.
        var toHud = GetParent<Control>().GetGlobalTransformWithCanvas().AffineInverse();
        var target = toHud * _relics.GetGlobalTransformWithCanvas().Origin;
        foreach (var holder in _relics.RelicNodes)
        {
            if (holder.IsVisibleInTree())
            {
                var relic = holder.Relic;
                var bottom = toHud * relic.GetGlobalTransformWithCanvas() * new Vector2(0, relic.Size.Y);
                target.Y = Mathf.Max(target.Y, bottom.Y);
            }
        }
        // MP placement: Place below last player.
        if (_lastPlayerRow is { } row && row.IsVisibleInTree())
            target.Y = Mathf.Max(target.Y, (toHud * row.GetGlobalTransformWithCanvas() * row.Size).Y);
        target.Y += 8;
        var scale = Mathf.Min(0.8f, (GetParent<Control>().Size.X - target.X * 2) / Width);
        Scale = Vector2.One * scale;
        Position = target;

        // Add a delay after each line to stagger it like a conversation.
        var y = 0f;
        for (var i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            // Text wrap can change size of the complaint after first calc.
            line.Size = new Vector2(Width, line.GetCombinedMinimumSize().Y);
            var age = _elapsed - i * Stagger;
            var progress = Math.Clamp(Math.Min(age, 2 * SlideTime + HoldTime - age) / SlideTime, 0, 1);
            var hiddenX = -line.Size.X - (target.X + 12) / scale;
            line.Position = new Vector2(hiddenX * (0.5f + 0.5f * Mathf.Cos(Mathf.Pi * (float)progress)), y);
            y += line.Size.Y + 4;
        }
    }
}
