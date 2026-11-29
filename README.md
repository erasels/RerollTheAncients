# Reroll the Ancient

This mod allows rerolling to a new ancient once per act. When an ancient is rerolled they give you a small downside because you made them angry >:( 
They can also have custom text that they say to you if you reroll away from them.

In multiplayer, you vote on what you want to do by either selecting the reroll button of a boon. Once everybody has either voted a boon or the reroll, the choices resolve.

## Effects
- Default: If not defined for an ancient you get a custom curse containing its name or just Ancient's if the name is longer than 10 characters which is a curse that removes itself from your deck after 2 combats.
- Orobas: You must pick a card for the next 2 card rewards.
- Tanx: At the start of the next combat, lose 1 Strength.
- Darv: Enchant one random card with Encumbered. It deals 1 less damage and gains 1 less Block.
- Vakuu: The first turn of the next combat is played for you.
- Nonupeipe: Your next combat drops only 1 Gold for you.
- Tezcatara: Downgrades up to 3 random upgraded cards for your next combat.
- Pael: You must Rest at the next campfire immediately before a boss.

The general idea of balance for a downside is that it should be rather mild, as to not discourage rerolling. Basically a minor annoyance for 1-2 combats or a very minor permanent downside.

## Modded ancients compatibility

Call `ModCompatDownside.RegisterDownside` with your ancient's event model ID, a function that returns the downside's description, and a function that applies the downside to the player. You can also supply extra hover tips.

This patch registers a Circlet downside when the mod is loaded. Replace `MyAncient` with yours.

```csharp
[HarmonyPatch(typeof(ModelDb), nameof(ModelDb.Init))]
internal static class RegisterAncientDownsidePatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        var register = AccessTools.TypeByName("RerollTheAncients.RerollTheAncientsCode.ModCompatDownside")
            ?.GetMethod("RegisterDownside")
            ?.CreateDelegate<Action<ModelId, Func<string>, Func<Player, Task>, Func<IEnumerable<IHoverTip>>?>>();

        register?.Invoke(ModelDb.GetId<MyAncient>(),
            () => ModelDb.Relic<Circlet>().Description.GetFormattedText(),
            RelicCmd.Obtain<Circlet>,
            HoverTipFactory.FromRelic<Circlet>);
    }
}
```

Pass `null` as the fourth argument for a downside without extra hover tips.

To add custom dialogue (complaints) when they get rerolled, you simply need to define strings like these in your `events.json`:
```
"REROLL_THE_ANCIENTS.MYACNIENTID.complain.0-0.ancient": "[thinky_dots]Be careful. I may have dripped on you...[/thinky_dots]",
"REROLL_THE_ANCIENTS.MYACNIENTID.complain.0-1.char": "[i]Pael drifts off, and you leave without waking him.[/i]",
"REROLL_THE_ANCIENTS.MYACNIENTID.complain.1-0.ancient": "[thinky_dots]Was it something I said? Or just the wax...?[/thinky_dots]",
```
This mostly follows the syntax of base game ancient dialogue. The first number in `0-0` represents a different possible set of dialogue, one will be rolled randomly each time.
The second number is the index within the sequence of that dialogue. So `1-2` would be the second set of dialogue with this being the third message within it.
The ending `.ancient` or `.char` decide whom the dialogue bubble is assigned to.

For testing there's the `rerollancient [start ancient] [optional result ancient]` console command, it will teleport you into the room of the given ancient with an unspent reroll.

## Deprecated

- Wax Seal turned your next Common, Uncommon, or Rare relic reward into wax that melted after 3 combats. Was added in [8cfa29d](https://github.com/erasels/RerollTheAncients/commit/8cfa29d).
- Discarded Find added a random Trash Heap card to your deck. It was added in [5b9ba6d](https://github.com/erasels/RerollTheAncients/commit/5b9ba6d).
- Sticky Residue originally enchanted a random non-Basic Block card with Goopy. It was added in [7f63240](https://github.com/erasels/RerollTheAncients/commit/7f63240).
