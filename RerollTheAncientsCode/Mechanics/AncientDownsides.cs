using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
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
            () => new LocString("static_hover_tips", "REROLL_THE_ANCIENTS-OROBAS.description").GetFormattedText(),
            IntenseCuriosity.Obtain)
    };

    /// <summary>Register by the ancient's event model ID. For other mods.</summary>
    /// <example>
    ///     <c>AncientDownsides.Register(new ModelId("EVENT", "MYMOD-MY_ANCIENT"), downside);</c>
    /// </example>
    public static void RegisterDownside(ModelId ancientId, AncientDownside downside)
    {
        ArgumentNullException.ThrowIfNull(ancientId);
        ArgumentNullException.ThrowIfNull(downside);
        Downsides[ancientId] = downside;
    }

    public static AncientDownside GetDownside(ModelId ancientId)
    {
        return Downsides.GetValueOrDefault(ancientId, GuiltyCurse);
    }
    
    // General/undefined downside
    private static readonly AncientDownside GuiltyCurse = new(
        DescribeGuilty,
        async player =>
        {
            var curse = player.RunState.CreateCard(ModelDb.Card<Guilty>(), player);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(curse, PileType.Deck));
        });

    private static string DescribeGuilty()
    {
        var text = new LocString("static_hover_tips", "REROLL_THE_ANCIENTS-CARD.description");
        text.Add("Item", ModelDb.Card<Guilty>().Title);
        return text.GetFormattedText();
    }
}
