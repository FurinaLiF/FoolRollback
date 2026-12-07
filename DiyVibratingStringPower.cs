using System;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace FoolRollback;

public sealed class DiyVibratingStringPower : PowerModel
{
    private CardModel? _cardThatGrantedFirstArrow;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task AfterArrowShot(Player owner, ArrowSlot? arrow, PlayerChoiceContext context, CardModel? source) =>
        arrow != null && Owner.Player == owner ? DrawForChange(context, owner) : Task.CompletedTask;

    public override Task AfterCardChangedPilesLate(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (!ReferenceEquals(card, _cardThatGrantedFirstArrow))
            return Task.CompletedTask;

        _cardThatGrantedFirstArrow = null;
        return DrawForChange(new BlockingPlayerChoiceContext(), card.Owner);
    }

    public static void Patch(Harmony harmony)
    {
        PatchTask(harmony, typeof(ArrowCmd), nameof(ArrowCmd.DislodgeArrow), nameof(BeforeDislodging), nameof(AfterDislodging),
            typeof(ICombatState), typeof(ImpaledPower), typeof(PlayerChoiceContext), typeof(CardModel));
        PatchTask(harmony, typeof(ArrowCmd), "ImpaleTarget", nameof(BeforeImpaling), nameof(AfterImpaling),
            typeof(Creature), typeof(ArrowSlot), typeof(AttackCommand), typeof(PlayerChoiceContext));
        PatchTask(harmony, typeof(ArrowCmd), "ImpaleTarget", nameof(BeforeImpaling), nameof(AfterImpaling),
            typeof(Creature), typeof(ArrowSlot), typeof(Func<Task>), typeof(PlayerChoiceContext), typeof(CardModel));
        PatchTask(harmony, typeof(Quiver), "OnPlay", nameof(BeforeQuiver), nameof(AfterQuiver));
        PatchTask(harmony, typeof(DiyMechanics), nameof(DiyMechanics.GainTemporaryArrow), nameof(BeforeBorrowing), nameof(AfterBorrowing));
        PatchTask(harmony, typeof(DiyBorrowedArrowPower), nameof(DiyBorrowedArrowPower.AfterSideTurnEndLate),
            nameof(BeforeExpiration), nameof(AfterExpiration));
        PatchTask(harmony, typeof(CardPile), nameof(CardPile.AddInternal), nameof(BeforeCardAdded), nameof(AfterCardAdded),
            typeof(CardModel), typeof(int), typeof(bool));
    }

    private static void PatchTask(Harmony harmony, Type target, string method, string prefix, string postfix, params Type[] args)
    {
        var original = AccessTools.DeclaredMethod(target, method, args.Length == 0 ? null : args)
            ?? throw new MissingMethodException(target.FullName, method);
        harmony.Patch(original, new HarmonyMethod(typeof(DiyVibratingStringPower), prefix),
            new HarmonyMethod(typeof(DiyVibratingStringPower), postfix));
    }

    private static void BeforeDislodging(ImpaledPower __1, out ArrowSlot? __state) =>
        __state = __1.Applier?.Player is { } player && ActivePower(player) != null ? __1.Arrows.FirstOrDefault() : null;

    private static void AfterDislodging(PlayerChoiceContext __2, ArrowSlot? __state, ref Task __result)
    {
        if (__state is { } arrow)
            __result = DrawAfterRetrieval(__result, arrow, __2);
    }

    // ImpaleTarget returns an arrow directly if an earlier AfterArrowShot listener killed the target.
    // Its normal retrieval path is already observed by DislodgeArrow.
    private static void BeforeImpaling(Creature __0, ArrowSlot __1, out bool __state) =>
        __state = __0.IsDead && !__1.IsAvailable && ActivePower(__1.owner) != null;

    private static void AfterImpaling(ArrowSlot __1, PlayerChoiceContext __3, bool __state, ref Task __result)
    {
        if (__state)
            __result = DrawAfterRetrieval(__result, __1, __3);
    }

    private static async Task DrawAfterRetrieval(Task command, ArrowSlot arrow, PlayerChoiceContext context)
    {
        await command;
        if (arrow.IsAvailable && arrow.owner.PlayerCombatState?.Arrows.Contains(arrow) == true &&
            ActivePower(arrow.owner) is { } power)
            await power.DrawForChange(context, arrow.owner);
    }

    private static void BeforeQuiver(Quiver __instance, out int __state) => __state = ObserveCount(__instance.Owner);

    private static void AfterQuiver(Quiver __instance, PlayerChoiceContext __0, int __state, ref Task __result)
    {
        if (__state >= 0)
            __result = DrawAfterGain(__result, __instance.Owner, __0, __state);
    }

    private static void BeforeBorrowing(CardModel __1, out int __state) => __state = ObserveCount(__1.Owner);

    private static void AfterBorrowing(PlayerChoiceContext __0, CardModel __1, int __state, ref Task __result)
    {
        if (__state >= 0)
            __result = DrawAfterGain(__result, __1.Owner, __0, __state);
    }

    private static int ObserveCount(Player player) => ActivePower(player) == null ? -1 : ArrowCmd.GetAvailableArrowCount(player);

    private static async Task DrawAfterGain(Task command, Player player, PlayerChoiceContext context, int before)
    {
        await command;
        int gained = ArrowCmd.GetAvailableArrowCount(player) - before;
        for (int i = 0; i < gained && ActivePower(player) is { } power; i++)
            await power.DrawForChange(context, player);
    }

    private static void BeforeExpiration(DiyBorrowedArrowPower __instance, out ArrowSlot[]? __state) =>
        __state = __instance.Owner.Player is { } player && ActivePower(player) != null
            ? player.PlayerCombatState?.Arrows.Where(arrow => arrow.IsAvailable).ToArray() : null;

    private static void AfterExpiration(DiyBorrowedArrowPower __instance, PlayerChoiceContext __0,
        ArrowSlot[]? __state, ref Task __result)
    {
        if (__state != null && __instance.Owner.Player is { } player)
            __result = DrawAfterExpiration(__result, player, __0, __state);
    }

    private static async Task DrawAfterExpiration(Task command, Player player, PlayerChoiceContext context, ArrowSlot[] before)
    {
        await command;
        // A batch of temporary arrows disappears together. An arrow that was already away
        // did not contribute to the available count and cannot trigger the power again.
        if (player.PlayerCombatState?.Arrows is { } remaining && before.Any(arrow => !remaining.Contains(arrow)) &&
            ActivePower(player) is { } power)
            await power.DrawForChange(context, player);
    }

    private static void BeforeCardAdded(CardPile __instance, CardModel __0, out DiyVibratingStringPower? __state)
    {
        // When a different character receives a Shoot card, the game may grant its first arrow.
        __state = __instance.IsCombatPile && __0.Tags.Contains(CardTag.Shoot) &&
            __0.Owner.PlayerCombatState?.Arrows.Count == 0 ? ActivePower(__0.Owner) : null;
    }

    private static void AfterCardAdded(CardModel __0, DiyVibratingStringPower? __state)
    {
        if (__state != null && ArrowCmd.GetAvailableArrowCount(__0.Owner) > 0)
            __state._cardThatGrantedFirstArrow = __0;
    }

    private static DiyVibratingStringPower? ActivePower(Player player) =>
        player.Creature.IsDead ? null : player.Creature.GetPower<DiyVibratingStringPower>();

    private async Task DrawForChange(PlayerChoiceContext context, Player player)
    {
        if (Owner.IsDead || Amount <= 0)
            return;

        Flash();
        await CardPileCmd.Draw(context, Amount, player);
    }
}
