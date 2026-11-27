using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Tanx downside
[Pool(typeof(EventRelicPool))]
public sealed class FalteringStrength : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/tanx.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/tanx_outline.png");
    protected override string BigIconPath => PackedIconPath;
    public override bool IsUsedUp => Spent;

    [SavedProperty]
    public bool Spent
    {
        get => Status == RelicStatus.Disabled;
        set => Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    public override async Task BeforeCombatStart()
    {
        if (Spent) return;

        Flash();
        Spent = true;
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, -1, Owner.Creature, null);
    }
}
