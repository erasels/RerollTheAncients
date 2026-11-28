using System.Globalization;
using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace RerollTheAncients.RerollTheAncientsCode.Cards;

[Pool(typeof(CurseCardPool))]
public sealed class AncientContempt() : CustomCardModel(-1, CardType.Curse, CardRarity.Curse, TargetType.None)
{
    private const int Duration = 2;
    private const string Background = "res://RerollTheAncients/contempt_background.png";
    private static readonly Dictionary<ModelId, Texture2D> Portraits = new();
    private int _combatsSeen;

    public override bool CanBeGeneratedByModifiers => false;
    public override int MaxUpgradeLevel => 0;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Combats", Duration)];

    [SavedProperty] 
    public string AncientEntry { get; set; } = "";

    [SavedProperty]
    public int CombatsSeen
    {
        get => _combatsSeen;
        set
        {
            AssertMutable();
            _combatsSeen = value;
            DynamicVars["Combats"].BaseValue = Duration - value;
        }
    }

    private AncientEventModel? Ancient => AncientEntry.Length == 0
        ? null
        : ModelDb.GetByIdOrNull<AncientEventModel>(new ModelId("EVENT", AncientEntry));

    public override string Title => TitleFor(Ancient);
    
    public override IEnumerable<string> AllPortraitPaths => [Background];
    // Add the ancient's map node icon on top of the bg to create the card art.
    public override Texture2D CustomPortrait
    {
        get
        {
            var ancient = Ancient;
            if (ancient != null && Portraits.TryGetValue(ancient.Id, out var portrait))
                return portrait;

            var background = ResourceLoader.Load<Texture2D>(Background);
            if (ancient?.MapIcon is not { } texture)
                return background;

            using var canvas = background.GetImage();
            using var icon = texture.GetImage();
            if (canvas.IsCompressed())
                canvas.Decompress();
            if (icon.IsCompressed())
                icon.Decompress();
            canvas.Convert(Image.Format.Rgba8);
            icon.Convert(Image.Format.Rgba8);
            var size = canvas.GetSize();
            var scale = Math.Min((float)size.X / icon.GetWidth(), (float)size.Y / icon.GetHeight()) * 0.75f;
            icon.Resize(Math.Max(1, Mathf.RoundToInt(icon.GetWidth() * scale)),
                Math.Max(1, Mathf.RoundToInt(icon.GetHeight() * scale)), Image.Interpolation.Lanczos);
            canvas.BlendRect(icon, new Rect2I(Vector2I.Zero, icon.GetSize()), (size - icon.GetSize()) / 2);
            return Portraits[ancient.Id] = ImageTexture.CreateFromImage(canvas);
        }
    }

    // Gets the name of the ancient and adds *'s Contempt to it, if it's too long, it just says Ancient. 
    internal static string TitleFor(AncientEventModel? ancient)
    {
        var name = ancient?.Title.GetFormattedText();
        var key = ModelDb.GetId<AncientContempt>().Entry;
        if (string.IsNullOrEmpty(name) || new StringInfo(name).LengthInTextElements > 10)
            return new LocString("cards", key + ".title").GetFormattedText();

        var title = new LocString("cards", key + ".namedTitle");
        title.Add("Ancient", name);
        return title.GetFormattedText();
    }

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        if (Pile?.Type == PileType.Deck && ++CombatsSeen >= Duration)
            await CardPileCmd.RemoveFromDeck(this);
    }
}