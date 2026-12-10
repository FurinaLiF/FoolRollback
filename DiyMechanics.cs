using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace FoolRollback;

internal static class DiyMechanics
{
    private sealed class OpeningHand
    {
        internal int Turn;
        internal int PreviousSadness;
        internal int Sadness;
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, OpeningHand> OpeningHands = new();
    private static readonly ConditionalWeakTable<CardModel, object> PreludeCards = new();

    private static readonly FieldInfo PowerData = RequiredField(typeof(PowerModel), "_internalData");
    private static readonly FieldInfo StretchPlay = RequiredField(RequiredDataType(typeof(StretchPower)), "cardPlay");
    private static readonly FieldInfo StretchBonus = RequiredField(RequiredDataType(typeof(StretchPower)), "gaveBonusBlock");
    private static readonly FieldInfo StretchAmount = RequiredField(RequiredDataType(typeof(StretchPower)), "amountWhenCardStarted");
    private static readonly FieldInfo ImpaledArrows = RequiredField(RequiredDataType(typeof(ImpaledPower)), "arrowSources");
    private static readonly FieldInfo ArrowSlots = RequiredField(typeof(PlayerCombatState), "_arrows");
    private static readonly FieldInfo ArrowsChanged = RequiredField(typeof(PlayerCombatState), nameof(PlayerCombatState.ArrowsChanged));

    internal static void Patch(Harmony harmony)
    {
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Title)),
            prefix: new HarmonyMethod(typeof(DiyMechanics), nameof(PreludeTitle)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Tags)),
            postfix: new HarmonyMethod(typeof(DiyMechanics), nameof(PreludeTags)));
        harmony.Patch(AccessTools.Method(typeof(Hook), nameof(Hook.BeforeHandDraw)),
            prefix: new HarmonyMethod(typeof(DiyMechanics), nameof(RememberOpeningHand)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.PackedIconPath)),
            prefix: new HarmonyMethod(typeof(DiyMechanics), nameof(PowerIcon)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(PowerModel), nameof(PowerModel.ResolvedBigIconPath)),
            prefix: new HarmonyMethod(typeof(DiyMechanics), nameof(BigPowerIcon)));
    }

    internal static int StretchUsed(CardModel card, CardPlay play)
    {
        if (card.Owner.Creature.GetPower<StretchPower>() is not { } stretch ||
            PowerData.GetValue(stretch) is not { } data ||
            !ReferenceEquals(StretchPlay.GetValue(data), play) ||
            StretchBonus.GetValue(data) is not true)
            return 0;

        // StretchPower consumes this snapshot at the end of this same card play.
        return (int)StretchAmount.GetValue(data)!;
    }

    internal static async Task GainTemporaryArrow(PlayerChoiceContext context, CardModel card)
    {
        var player = card.Owner;
        if (player.PlayerCombatState is not { } combat)
            return;

        var creature = player.Creature;
        var power = await PowerCmd.Apply<DiyBorrowedArrowPower>(context, creature, 1, creature, card);
        if (power == null || !creature.Powers.Contains(power))
            return;

        ArrowCmd.GainArrowSlot(player);
        power.Track(combat.Arrows.Last());
    }

    internal static async Task ExpireTemporaryArrows(PlayerCombatState combat, ICombatState state, IReadOnlyList<ArrowSlot> arrows)
    {
        var slots = (List<ArrowSlot>)ArrowSlots.GetValue(combat)!;
        foreach (var arrow in arrows)
        {
            // Strip only this slot, including when it shares an impalement with permanent arrows.
            var impalements = state.Creatures.SelectMany(c => c.GetPowerInstances<ImpaledPower>())
                .Where(power => power.Arrows.Contains(arrow)).ToArray();
            foreach (var impalement in impalements)
            {
                var sources = (List<ArrowSlot>)ImpaledArrows.GetValue(PowerData.GetValue(impalement))!;
                sources.Remove(arrow);
                await impalement.RemoveIfNoArrows();
            }

            if (arrow.Status == ArrowStatus.Away)
                arrow.Status = ArrowStatus.Retrieved;
            slots.Remove(arrow);
        }
        ((Action?)ArrowsChanged.GetValue(combat))?.Invoke();
    }

    internal static void MarkPrelude(CardModel card)
    {
        PreludeCards.GetOrCreateValue(card);
        if (card.Pile?.Type == PileType.Hand)
            NCard.FindOnTable(card)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
    }

    private static bool PreludeTitle(CardModel __instance, ref string __result)
    {
        if (!PreludeCards.TryGetValue(__instance, out _))
            return true;

        var title = LocManager.Instance?.Language is "zhs" or "zht" ? "啾啾叽叽" : "Cho Cho Ki Ki";
        var level = __instance.CurrentUpgradeLevel;
        __result = level == 0 ? title : __instance.MaxUpgradeLevel > 1 ? $"{title}+{level}" : title + "+";
        return false;
    }

    private static void PreludeTags(CardModel __instance, ref IEnumerable<CardTag> __result)
    {
        if (PreludeCards.TryGetValue(__instance, out _))
        {
            __result = __result.Where(tag => tag is not (CardTag.Ki or CardTag.Wah or CardTag.Cho))
                .Concat(new[] { CardTag.Cho, CardTag.Ki });
        }
    }

    private static void RememberOpeningHand(Player player)
    {
        if (player.PlayerCombatState is not { } combat)
            return;

        var opening = OpeningHands.GetOrCreateValue(combat);
        if (opening.Turn == combat.TurnNumber)
            return;

        opening.Turn = combat.TurnNumber;
        opening.PreviousSadness = opening.Sadness;
        opening.Sadness = CountSadness(player);
    }

    internal static int CountSadness(Player player) => PileType.Hand.GetPile(player).Cards.Count(card => card is Sadness);

    internal static bool OpeningSadnessIncreased(Player player) =>
        player.PlayerCombatState is { } combat &&
        OpeningHands.TryGetValue(combat, out var opening) &&
        opening.Turn == combat.TurnNumber && opening.Turn > 1 &&
        opening.Sadness > opening.PreviousSadness;

    private static PowerModel? IconSource(PowerModel power) => power switch
    {
        DiyRiverPower => ModelDb.Power<EnergyNextTurnPower>(),
        DiyBorrowedArrowPower => ModelDb.Power<AimPower>(),
        DiyBittersweetPower => ModelDb.Power<StrengthPower>(),
        DiyForeseePower => ModelDb.Power<DrawCardsNextTurnPower>(),
        DiyVibratingStringPower => ModelDb.Power<DrawCardsNextTurnPower>(),
        _ => null
    };

    private static bool PowerIcon(PowerModel __instance, ref string __result)
    {
        if (IconSource(__instance) is not { } source)
            return true;

        __result = source.PackedIconPath;
        return false;
    }

    private static bool BigPowerIcon(PowerModel __instance, ref string __result)
    {
        if (IconSource(__instance) is not { } source)
            return true;

        __result = source.ResolvedBigIconPath;
        return false;
    }

    private static Type RequiredDataType(Type type) =>
        AccessTools.Inner(type, "Data") ?? throw new MissingMemberException(type.FullName, "Data");

    private static FieldInfo RequiredField(Type type, string name) =>
        AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);
}
