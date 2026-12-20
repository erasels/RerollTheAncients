using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using RerollTheAncients.RerollTheAncientsCode.Cards;
using MegaCrit.Sts2.Core.Models.Events;
using RerollTheAncients.RerollTheAncientsCode.Enchantments;
using RerollTheAncients.RerollTheAncientsCode.Relics;

namespace RerollTheAncients.RerollTheAncientsCode.Mechanics;

/// <summary>Provides custom text that is shown as the button description and method to obtain the downside.</summary>
public sealed class AncientDownside(Func<string> describe, Func<Player, Task> apply)
{
    // Can be automated but allows for adding flavor if needed.
    public string Description => describe();

    public Func<IEnumerable<IHoverTip>> GetHoverTips { get; init; } = () => [];

    public Task Apply(Player player)
    {
        return apply(player);
    }
}

public static class AncientDownsides
{
    // List of base game ancients.
    private static readonly Dictionary<ModelId, AncientDownside> Downsides = new()
    {
        // Neow
        [ModelDb.GetId<Neow>()] = new AncientDownside(
            () => ModelDb.Relic<LingeringWeakness>().DynamicDescription.GetFormattedText(),
            RelicCmd.Obtain<LingeringWeakness>),

        // Darv
        [ModelDb.GetId<Darv>()] = new AncientDownside(
            () => ModelDb.Relic<DeadWeight>().Description.GetFormattedText(),
            RelicCmd.Obtain<DeadWeight>)
        {
            GetHoverTips = () => HoverTipFactory.FromEnchantment<Encumbered>()
        },

        // Tanx
        [ModelDb.GetId<Tanx>()] = new AncientDownside(
            () => ModelDb.Relic<FalteringStrength>().Description.GetFormattedText(),
            RelicCmd.Obtain<FalteringStrength>),
        
        // Vakuu
        [ModelDb.GetId<Vakuu>()] = new AncientDownside(
            () => ModelDb.Relic<UninvitedWhisper>().Description.GetFormattedText(),
            RelicCmd.Obtain<UninvitedWhisper>),
        
        // Pael
        [ModelDb.GetId<Pael>()] = new AncientDownside(
            () => ModelDb.Relic<StickyResidue>().Description.GetFormattedText(),
            RelicCmd.Obtain<StickyResidue>),

        // Tezcatara
        [ModelDb.GetId<Tezcatara>()] = new AncientDownside(
            () => ModelDb.Relic<BurntCookie>().Description.GetFormattedText(),
            RelicCmd.Obtain<BurntCookie>),

        // Nonupeipe
        [ModelDb.GetId<Nonupeipe>()] = new AncientDownside(
            () => ModelDb.Relic<LastCoin>().Description.GetFormattedText(),
            RelicCmd.Obtain<LastCoin>),

        // Orobas
        [ModelDb.GetId<Orobas>()] = new AncientDownside(
            () => ModelDb.Relic<IntenseCuriosity>().DynamicDescription.GetFormattedText(),
            IntenseCuriosity.Obtain)
    };

    // Adds downside to list.
    public static void RegisterDownside(ModelId ancientId, AncientDownside downside)
    {
        ArgumentNullException.ThrowIfNull(ancientId);
        ArgumentNullException.ThrowIfNull(downside);
        Downsides[ancientId] = downside;
    }

    public static AncientDownside GetDownside(ModelId ancientId)
    {
        if (Downsides.TryGetValue(ancientId, out var downside))
            return downside;

        // If no downside is defined, instead give the dynamic Contempt curse.
        return new AncientDownside(() =>
        {
            var text = new LocString("static_hover_tips", "REROLL_THE_ANCIENTS-CARD.description");
            text.Add("Item", AncientContempt.TitleFor(ModelDb.GetByIdOrNull<AncientEventModel>(ancientId)));
            return text.GetFormattedText();
        }, async player =>
        {
            var curse = (AncientContempt)player.RunState.CreateCard(ModelDb.Card<AncientContempt>(), player);
            curse.AncientEntry = ancientId.Entry;
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(curse, PileType.Deck));
        })
        {
            GetHoverTips = () =>
            {
                var preview = (AncientContempt)ModelDb.Card<AncientContempt>().MutableClone();
                preview.AncientEntry = ancientId.Entry;
                return [HoverTipFactory.FromCard(preview)];
            }
        };
    }
}
