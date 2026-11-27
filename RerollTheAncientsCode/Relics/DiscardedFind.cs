using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Darv downside
[Pool(typeof(EventRelicPool))]
public sealed class DiscardedFind : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/darv.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/darv_outline.png");
    protected override string BigIconPath => PackedIconPath;

    public override bool HasUponPickupEffect => true;

    public override async Task AfterObtained()
    {
        var model = Owner.PlayerRng.NonCombatGeneration.NextItem(TrashHeap.Cards)!;
        var card = Owner.RunState.CreateCard(model, Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck));
    }
}
