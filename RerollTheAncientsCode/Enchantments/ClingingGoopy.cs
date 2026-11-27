using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace RerollTheAncients.RerollTheAncientsCode.Enchantments;

// Basically copied from Goopy. Doesn't limit itself to Defends.
public sealed class ClingingGoopy : CustomEnchantmentModel
{
    protected override string CustomIconPath => ModelDb.Enchantment<Goopy>().IconPath;
    public override bool HasExtraCardText => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

    public override bool CanEnchant(CardModel card)
    {
        return card.Rarity != CardRarity.Basic && card.GainsBlock && base.CanEnchant(card);
    }

    protected override void OnEnchant()
    {
        Card.AddKeyword(CardKeyword.Exhaust);
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card == Card)
        {
            Amount++;
            if (Card.DeckVersion?.Enchantment is ClingingGoopy permanent)
                permanent.Amount++;
        }

        return Task.CompletedTask;
    }

    public override decimal EnchantBlockAdditive(decimal originalBlock)
    {
        return Amount - 1;
    }
}