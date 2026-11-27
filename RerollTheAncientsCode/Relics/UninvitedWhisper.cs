using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace RerollTheAncients.RerollTheAncientsCode.Relics;

// Vakuu downside
[Pool(typeof(EventRelicPool))]
public sealed class UninvitedWhisper : CustomRelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;
    public override string PackedIconPath => ImageHelper.GetImagePath("ui/run_history/vakuu.png");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("ui/run_history/vakuu_outline.png");
    protected override string BigIconPath => PackedIconPath;
    public override bool IsUsedUp => Spent;

    [SavedProperty]
    public bool Spent
    {
        get => Status == RelicStatus.Disabled;
        set => Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
    }

    // Bit of a hack to call Earring code in case the logic gets changed in the future.
    public override async Task AfterAutoPrePlayPhaseEnteredLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (Spent || player != Owner || player.PlayerCombatState!.TurnNumber != 1) 
            return;

        Flash();
        Spent = true;
        // No need to execute the logic if Earring is already present somehow.
        if (Owner.GetRelic<WhisperingEarring>() is { IsMelted: false }) 
            return;

        var earring = ModelDb.Relic<WhisperingEarring>().ToMutable();
        earring.Owner = Owner;
        await earring.AfterAutoPrePlayPhaseEnteredLate(choiceContext, player);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        // Safeguard for modded wackyness.
        Spent = true;
        return Task.CompletedTask;
    }
}