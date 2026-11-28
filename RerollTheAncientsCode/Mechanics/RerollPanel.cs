using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using RerollTheAncients.RerollTheAncientsCode.Mechanics.Multiplayer;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Shows the reroll button, its cost and what was voted on.</summary>
internal partial class RerollPanel : VBoxContainer
{
    private const float Width = 280;
    private const float Diameter = 156;
    private readonly NButton _button = new();
    private readonly Dictionary<Player, (TextureRect Reroll, TextureRect Boon)> _icons = [];
    private readonly Dictionary<int, NinePatchRect> _outlines = [];
    private AncientEventModel _ancient = null!;
    private bool _disabled;
    private NEventOptionButton _firstBoon = null!;
    private NAncientEventLayout _layout = null!;
    private RerollVoting.Visit _visit = null!;

    private static LocString GetLocText(string key)
    {
        return new LocString("events", $"REROLL_THE_ANCIENTS.reroll.{key}");
    }

    // Set up the panel after the ancient's boon buttons are in place.
    public override void _Ready()
    {
        _layout = GetParent<NAncientEventLayout>();
        _ancient = (AncientEventModel)_layout._event;
        _visit = RerollVoting.GetVisit(AncientReroll.CurrentVisit(_ancient)!);
        _firstBoon = _layout.OptionButtons.First();
        var players = _ancient.Owner!.RunState.Players;
        var multiplayer = players.Count > 1;
        
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(Width, 0);
        AddThemeConstantOverride("separation", 10);

        // Get the reroll cost of the current ancient.
        var downside = AncientDownsides.GetDownside(_ancient.Id);
        var cost = GetLocText("cost");
        cost.Add("Downside", downside.Description);

        // Button handling and image setup.
        _button.CustomMinimumSize = Vector2.One * Diameter;
        _button.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _button.FocusMode = FocusModeEnum.All;
        AddChild(_button);
        var image = new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://RerollTheAncients/rerollButton.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore
        };
        _button.AddChild(image);
        image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _button.Released += _ => RerollVoting.Select(_ancient, RerollVoting.Reroll);

        // Show the reroll rules and any extra downside details on hover/controller focus.
        _button.Focused += _ =>
        {
            image.Modulate = new Color(1.2f, 1.2f, 1.2f);
            NHoverTipSet.CreateAndShow(_button, new List<IHoverTip>
            {
                new HoverTip(GetLocText("title"), GetLocText(multiplayer ? "vote.details" : "details"))
            }.Concat(downside.GetHoverTips()), HoverTipAlignment.Right);
        };
        _button.Unfocused += _ =>
        {
            image.Modulate = Colors.White;
            NHoverTipSet.Remove(_button);
        };

        // Add reroll cost display and voter icon locations.
        AddCaption(cost.GetFormattedText());
        if (multiplayer)
            for (var i = 0; i < players.Count; i++)
                AddVoter(players[i], i, players.Count);

        // Add left as option to move to reroll button from boons.
        foreach (var boon in _layout.OptionButtons)
        {
            boon.FocusNeighborLeft = _button.GetPath();
            if (multiplayer)
            {
                // Setup red outline for MP boon vote tracking.
                var ring = (NinePatchRect)boon._outline.Duplicate();
                ring.Modulate = new Color(1f, 0.16f, 0.18f);
                ring.MouseFilter = MouseFilterEnum.Ignore;
                ring.Hide();
                boon.AddChild(ring);
                _outlines.Add(boon.Index, ring);
            }
        }

        _button.FocusNeighborRight = _firstBoon.GetPath();
    }

    // Create dark box with reroll title and cost (below button).
    private void AddCaption(string cost)
    {
        var background = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        var style = new StyleBoxFlat { BgColor = new Color(0.04f, 0.06f, 0.08f, 0.6f) };
        style.SetCornerRadiusAll(8);
        foreach (var side in new[] { Side.Left, Side.Right, Side.Top, Side.Bottom })
            style.SetContentMargin(side, 8);
        background.AddThemeStyleboxOverride("panel", style);
        AddChild(background);
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        background.AddChild(lines);
        AddText(lines, $"[gold]{GetLocText("title").GetFormattedText()}[/gold]", 23); // title
        AddText(lines, cost, 19); // cost
    }

    private void AddText(Control parent, string text, int fontSize)
    {
        var label = new MegaRichTextLabel
        {
            AutoSizeEnabled = false,
            FitContent = true, 
            BbcodeEnabled = true, 
            ScrollActive = false,
            MouseFilter = MouseFilterEnum.Ignore, 
            HorizontalAlignment = HorizontalAlignment.Center
        };
        
        // Copy font choices of boons.
        var source = _firstBoon._label;
        foreach (var key in new[] { "normal_font", "bold_font", "italics_font" })
            label.AddThemeFontOverride(key, source.GetThemeFont(key));
        label.AddThemeFontSizeOverride("normal_font_size", fontSize);
        label.AddThemeFontSizeOverride("bold_font_size", fontSize);
        
        parent.AddChild(label);
        label.Text = text;
    }

    // Create vote icon like map node votes.
    private static TextureRect CreateVoteIcon(Player player)
    {
        var icon = SceneHelper.Instantiate<TextureRect>("ui/multiplayer_vote_icon");
        icon.Texture = player.Character.IconTexture;
        var outline = icon.GetNode<TextureRect>("Outline");
        outline.Texture = player.Character.IconOutlineTexture;
        outline.MouseFilter = MouseFilterEnum.Ignore;
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.CustomMinimumSize = Vector2.Zero;
        icon.Hide();
        return icon;
    }

    // Give each player a spot for their vote in both groups.
    private void AddVoter(Player player, int slot, int count)
    {
        var icon = CreateVoteIcon(player);
        // Space reroll votes around the button.
        var radius = Diameter * 0.46f;
        var size = Math.Min(36, 1.8f * radius * Mathf.Sin(Mathf.Pi / count));
        icon.Size = Vector2.One * size;
        icon.Position = Vector2.One * ((Diameter - size) / 2) + Vector2.Up.Rotated(Mathf.Tau * slot / count) * radius;
        _button.AddChild(icon);

        // Boon votes are above the first boon option.
        var boonIcon = CreateVoteIcon(player);
        _firstBoon.AddChild(boonIcon);
        boonIcon.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        _icons.Add(player, (icon, boonIcon));
    }

    // Keep this lined up with the offers and show current votes.
    public override void _Process(double delta)
    {
        Visible = _layout.IsDialogueOnLastLine && !_ancient.IsFinished;
        if (!IsInsideTree() || !Visible)
            return;

        // Fit to the left of the boon choices.
        var gutter = _layout._optionsContainer.GlobalPosition.X - _layout.GlobalPosition.X;
        var scale = Mathf.Clamp((gutter - 24) / Width, 0.45f, 1f);
        Scale = Vector2.One * scale;
        Position = new Vector2(Math.Max(4, (gutter - Width * scale) / 2), _layout.Size.Y * 0.60f - Size.Y * scale / 2);

        // When voting closes dim the button and move controller focus back to the boons.
        if (_visit.Closed && !_disabled)
        {
            _disabled = true;
            if (_button.HasFocus())
                _layout.DefaultFocusedControl?.GrabFocus();
            _button.Disable();
            Modulate = new Color(0.5f, 0.5f, 0.5f);
            foreach (var boon in _layout.OptionButtons)
                boon.FocusNeighborLeft = boon.GetPath();
        }

        if (_icons.Count == 0)
            return;

        // Display current votes.
        var spacing = Math.Min(36f, (_firstBoon.Size.X - 16) / _icons.Count);
        var boonVoters = 0;
        foreach (var (player, icons) in _icons)
        {
            var voted = _visit.Choices.TryGetValue(player.NetId, out var choice);
            icons.Reroll.Visible = voted && choice == RerollVoting.Reroll;
            icons.Boon.Visible = voted && choice >= 0;
            if (icons.Boon.Visible)
            {
                icons.Boon.Size = Vector2.One * (spacing * 0.9f);
                icons.Boon.Position = new Vector2(_firstBoon.Size.X - 8 - ++boonVoters * spacing, -spacing);
            }
        }

        // Display selected ancient boon during voting process (red outline).
        var selected = _visit.Choices.GetValueOrDefault(_ancient.Owner!.NetId, RerollVoting.Reroll);
        foreach (var (index, outline) in _outlines)
            outline.Visible = index == selected;
    }

    public override void _ExitTree()
    {
        NHoverTipSet.Remove(_button);
    }
}