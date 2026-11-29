using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.ValueProps;

namespace RerollTheAncients.RerollTheAncientsCode.Enchantments;

public sealed class Encumbered : CustomEnchantmentModel
{
    protected override string CustomIconPath => "res://RerollTheAncients/encumbered.png";

    public override bool CanEnchant(CardModel card) => base.CanEnchant(card) && (card.GainsBlock || card.Type == CardType.Attack);

    public override decimal EnchantDamageAdditive(decimal originalDamage, ValueProp props)
    {
        return props.IsPoweredAttack() || Card.DynamicVars.Values.OfType<DamageVar>()
            .Any(damage => damage.Props == props && props.HasFlag(ValueProp.Move)) ? -Amount : 0;
    }

    public override decimal EnchantBlockAdditive(decimal originalBlock) => -Amount;
}
