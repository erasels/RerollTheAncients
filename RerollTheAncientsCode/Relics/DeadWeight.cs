using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using RerollTheAncients.RerollTheAncientsCode.Enchantments;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Darv downside
[Pool(typeof(EventRelicPool))]
public sealed class DeadWeight : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/darv.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/darv_outline.png");
    protected override string BigIconPath => PackedIconPath;
    public override bool HasUponPickupEffect => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromEnchantment<Encumbered>();

    public override Task AfterObtained()
    {
        var enchantment = ModelDb.Enchantment<Encumbered>();
        var eligible = PileType.Deck.GetPile(Owner).Cards.Where(enchantment.CanEnchant).ToList();
        if (eligible.Count > 0)
        {
            var card = Owner.PlayerRng.NonCombatGeneration.NextItem(eligible)!;
            CardCmd.Enchant<Encumbered>(card, 1);
            NRun.Instance?.GlobalUi.CardPreviewContainer.AddChildSafely(NCardEnchantVfx.Create(card));
        }

        return Task.CompletedTask;
    }
}