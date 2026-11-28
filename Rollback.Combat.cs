using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;

using MegaCrit.Sts2.Core.ValueProps;

namespace FoolRollback;

public static partial class FoolRollbackMod
{
    private sealed class PowerState { public int Count; }
    private static readonly ConditionalWeakTable<TunePower, PowerState> TuneCharges = new();
    private static readonly ConditionalWeakTable<MythicFormPower, PowerState> UpgradedTarot = new();
    private static readonly Type[] PlayReplacements =
    {
        typeof(Growth), typeof(ArrowStab), typeof(ChoChorus), typeof(Tune), typeof(Recall),
        typeof(BlossomShot), typeof(WahKi), typeof(MythicForm), typeof(TheHierophant), typeof(TheSun), typeof(AllIsWell)
    };

    private static void PatchCombat(Harmony harmony)
    {
        foreach (var type in PlayReplacements) Patch(harmony, type, "OnPlay", prefix: nameof(OldPlay));
        foreach (var type in new[] { typeof(Growth), typeof(ArrowStab), typeof(WahSymphony), typeof(AllIsWell) })
            Patch(harmony, type, "get_CanonicalVars", postfix: nameof(OldVarSet));
        foreach (var type in new[] { typeof(Growth), typeof(ArrowStab) })
            Patch(harmony, type, "OnUpgrade", prefix: nameof(OldVariableUpgrade));
        Patch(harmony, typeof(Growth), "get_GainsBlock", postfix: nameof(NoBlock));
        Patch(harmony, typeof(BlossomShot), "get_ExtraHoverTips", postfix: nameof(BlossomHoverTips));
        Patch(harmony, typeof(TunePower), nameof(TunePower.AfterCardPlayed), prefix: nameof(SkipTuneUpgrade));
        Patch(harmony, typeof(AbstractModel), nameof(AbstractModel.AfterSideTurnEnd), postfix: nameof(ChargeTune));
        Patch(harmony, typeof(AbstractModel), nameof(AbstractModel.BeforeCardPlayed), postfix: nameof(SpendTune));
        Patch(harmony, typeof(AbstractModel), nameof(AbstractModel.TryModifyEnergyCostInCombatLate), postfix: nameof(TuneCost));
        Patch(harmony, typeof(MythicFormPower), nameof(MythicFormPower.BeforeHandDraw), prefix: nameof(MythicDraw));
        Patch(harmony, typeof(KiVersePower), nameof(KiVersePower.ModifyCardPlayCount), postfix: nameof(RepeatKi));
        Patch(harmony, typeof(ArrowCmd), "ImpaleTarget", prefix: nameof(QuietusArrow),
            args: new[] { typeof(Creature), typeof(ArrowSlot), typeof(AttackCommand), typeof(PlayerChoiceContext) });
        Patch(harmony, typeof(ArrowCmd), "ImpaleTarget", prefix: nameof(QuietusArrowCallback),
            args: new[] { typeof(Creature), typeof(ArrowSlot), typeof(Func<Task>), typeof(PlayerChoiceContext), typeof(CardModel) });
        Patch(harmony, typeof(FoolCardPool), "GenerateAllCards", postfix: nameof(RemoveOptimism));
    }

    private static void OldVarSet(CardModel __instance, ref IEnumerable<DynamicVar> __result)
    {
        switch (__instance)
        {
            case Growth:
                __result = new DynamicVar[] { new PowerVar<StretchPower>(4) };
                break;
            case ArrowStab:
                __result = new DynamicVar[] { new DamageVar(9, ValueProp.Move) };
                break;
            case AllIsWell:
                __result = new DynamicVar[] {
                    new CalculationBaseVar(5),
                    new CalculationExtraVar(3),
                    new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, _) =>
                        CombatManager.Instance.History.Entries.OfType<CardGeneratedEntry>()
                            .Count(entry => entry.Creator == card.Owner && entry.Card is Sadness))
                };
                break;
            case WahSymphony:
                __result = __result.Select(v => v is CalculatedDamageVar
                    ? new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
                        card.Owner.PlayerCombatState!.AllCards.Count(c =>
                            c.Tags.Contains(CardTag.Wah) || c.Tags.Contains(CardTag.Cho) || c.Tags.Contains(CardTag.Ki)))
                    : v).ToArray();
                break;
        }
    }

    private static bool OldVariableUpgrade(CardModel __instance)
    {
        if (__instance is Growth) __instance.DynamicVars["StretchPower"].UpgradeValueBy(2);
        else __instance.DynamicVars.Damage.UpgradeValueBy(3);
        return false;
    }

    private static void NoBlock(ref bool __result) => __result = false;

    private static bool OldPlay(CardModel __instance, PlayerChoiceContext choiceContext, CardPlay cardPlay, ref Task __result)
    {
        __result = Play(__instance, choiceContext, cardPlay);
        return false;
    }

    private static async Task Play(CardModel card, PlayerChoiceContext context, CardPlay play)
    {
        var owner = card.Owner;
        var creature = owner.Creature;
        switch (card)
        {
            case Growth:
                int exhausted = 0;
                foreach (var sadness in PileType.Hand.GetPile(owner).Cards.OfType<Sadness>().ToArray())
                    if (await CardCmd.Exhaust(context, sadness) != null) exhausted++;
                if (exhausted > 0)
                    await PowerCmd.Apply<StretchPower>(context, creature, exhausted * card.DynamicVars["StretchPower"].BaseValue, creature, card);
                break;
            case ArrowStab:
                await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).FromCard(card, play)
                    .Targeting(play.Target!).WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3").Execute(context);
                if (ArrowCmd.PlayerHasAnyArrows(owner))
                    await RetrieveFromDiscard(card, context, PileType.Hand, c => c.Tags.Contains(CardTag.Shoot));
                break;
            case Tune:
                await CreatureCmd.TriggerAnim(creature, "PowerUp", owner.Character.PowerUpAnimDelay);
                await PowerCmd.Apply<TunePower>(context, creature, 1, creature, card);
                break;
            case Recall:
                if (ArrowCmd.CreatureIsImpaledByPlayersArrow(play.Target!, owner))
                {
                    while (ArrowCmd.CreatureIsImpaledByPlayersArrow(play.Target!, owner))
                        await ArrowCmd.DislodgeArrow(play.Target!, owner, context, card);
                    await RetrieveFromDiscard(card, context, PileType.Hand);
                }
                break;
            case ChoChorus:
                await CreatureCmd.TriggerAnim(creature, "PowerUp", owner.Character.PowerUpAnimDelay);
                await MelodyCmd.PlayMelodyVfx(creature, CardTag.Cho);
                await CreatureCmd.GainBlock(creature, card.DynamicVars.Block, play);
                var candidates = PileType.Hand.GetPile(owner).Cards
                    .Where(c => c.Tags.Contains(CardTag.Wah) || c.Tags.Contains(CardTag.Ki))
                    .ToArray();
                var combat = CombatManager.Instance;
                foreach (var candidate in candidates)
                {
                    if (combat.IsOverOrEnding) break;
                    if (candidate.Pile?.Type != PileType.Hand) continue;
                    int finishedBefore = CountCompletedAutoplays(combat, candidate);
                    await CardCmd.AutoPlay(context, candidate, null);
                    if (combat.IsOverOrEnding || CountCompletedAutoplays(combat, candidate) == finishedBefore) continue;
                    await PlayerCmd.GainEnergy(1, owner);
                    await CardPileCmd.Draw(context, 1, owner);
                }
                break;
            case BlossomShot:
                var target = play.Target ?? throw new InvalidOperationException("Blossom Shot requires an enemy target.");
                if (target.IsDead || !ArrowCmd.PlayerHasAnyArrows(owner)) break;
                int hitCount = 1;
                foreach (var sadness in PileType.Hand.GetPile(owner).Cards.OfType<Sadness>().ToArray())
                {
                    if (sadness.Pile?.Type == PileType.Hand && (await CardCmd.Exhaust(context, sadness))?.success == true)
                        hitCount++;
                }
                if (target.IsDead || CombatManager.Instance.IsOverOrEnding) break;
                var attack = DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).WithHitCount(hitCount).OnlyPlayAnimOnce()
                    .FromArrow().FromCard(card, play).Targeting(target)
                    .WithAttackerAnim(Fool.GetShootBowAnimIfApplicable(owner.Character), Fool.GetShootBowDelayIfApplicable(owner.Character))
                    .WithAttackerFx(null, "event:/sfx/characters/fool/fool_shot").WithHitFx("vfx/vfx_attack_slash");
                await ArrowCmd.ShootArrowAtTarget(target, owner, attack, context);
                break;
            case WahKi:
                await MelodyCmd.PlayMelodyVfx(creature, CardTag.Wah);
                await MelodyCmd.PlayMelodyVfx(creature, CardTag.Ki);
                await DamageCmd.Attack(card.DynamicVars.Damage.BaseValue).Targeting(play.Target!).WithHitCount(2)
                    .FromCard(card, play).WithHitFx("vfx/vfx_attack_blunt").Execute(context);
                await PowerCmd.Apply<EnergyNextTurnPower>(context, creature, 1, creature, card);
                await PowerCmd.Apply<DrawCardsNextTurnPower>(context, creature, 1, creature, card);
                break;
            case MythicForm:
                await CreatureCmd.TriggerAnim(creature, "PowerUp", owner.Character.PowerUpAnimDelay);
                var form = await PowerCmd.Apply<MythicFormPower>(context, creature, 1, creature, card);
                if (form != null && card.IsUpgraded) UpgradedTarot.GetOrCreateValue(form).Count++;
                break;
            case TheHierophant:
                var pool = ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(owner.UnlockState, card.RunState!.CardMultiplayerConstraint);
                var cards = CardFactory.GetDistinctForCombat(owner, pool, card.DynamicVars.Cards.IntValue, owner.RunState.Rng.CombatCardGeneration).ToList();
                foreach (var generated in cards) generated.EnergyCost.AddThisTurn(-1, reduceOnly: true);
                await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, owner);
                break;
            case AllIsWell:
                var block = card.DynamicVars.CalculatedBlock;
                await CreatureCmd.GainBlock(creature, block.Calculate(creature), block.Props, play);
                break;
            case TheSun:
                await CardPileCmd.Draw(context, card.DynamicVars.Cards.BaseValue, owner);
                await PlayerCmd.GainEnergy(card.DynamicVars.Energy.IntValue, owner);
                await CardPileCmd.AddToCombatAndPreview<Soot>(creature, PileType.Discard, 1, owner);
                break;
            default:
                throw new InvalidOperationException($"No legacy OnPlay for {card.GetType().Name}.");
        }
    }

    private static async Task RetrieveFromDiscard(CardModel card, PlayerChoiceContext context, PileType destination, Func<CardModel, bool>? filter = null)
    {
        var pile = PileType.Discard.GetPile(card.Owner);
        var eligible = pile.Cards.Where(c => filter == null || filter(c)).ToArray();
        if (eligible.Length == 0) return;

        var prefs = new CardSelectorPrefs(new LocString("cards", card is ArrowStab ? "ARROW_STAB.rollbackPrompt" : "RECALL.rollbackPrompt"), 1);
        var selected = (await CardSelectCmd.FromCombatPile(context, pile, card.Owner, prefs, filter)).FirstOrDefault();
        if (selected != null) await CardPileCmd.Add(selected, destination, CardPilePosition.Top);
    }

    private static int CountCompletedAutoplays(CombatManager combat, CardModel card) =>
        combat.History.CardPlaysFinished.Count(entry => entry.CardPlay.Card == card &&
            entry.CardPlay.IsAutoPlay && entry.CardPlay.PlayIndex == 0);

    private static void BlossomHoverTips(BlossomShot __instance, ref IEnumerable<IHoverTip> __result)
    {
        var owner = __instance.IsMutable && __instance.Pile?.IsCombatPile == true ? __instance.Owner : null;
        __result = new[] { HoverTipFactory.ForArrow(owner), HoverTipFactory.FromCard<Sadness>() };
    }

    private static bool SkipTuneUpgrade(ref Task __result)
    {
        __result = Task.CompletedTask;
        return false;
    }

    private static void ChargeTune(AbstractModel __instance, IEnumerable<Creature> participants)
    {
        if (__instance is TunePower tune && participants.Contains(tune.Owner) && tune.Owner.Player is { } player && MelodyCmd.PlayedKiThisTurn(player))
        {

            TuneCharges.GetOrCreateValue(tune).Count += tune.Amount;
        }
    }

    private static void TuneCost(AbstractModel __instance, CardModel card, ref decimal modifiedCost, ref bool __result)
    {
        if (__instance is TunePower tune && card.Owner.Creature == tune.Owner &&
            TuneCharges.TryGetValue(tune, out var charges) && charges.Count > 0)
        {
            modifiedCost = 0;
            __result = true;
        }
    }

    private static void SpendTune(AbstractModel __instance, CardPlay cardPlay)
    {
        if (__instance is TunePower tune && cardPlay.Player.Creature == tune.Owner && cardPlay.PlayIndex == 0 &&
            TuneCharges.TryGetValue(tune, out var charges) && charges.Count > 0)
            charges.Count--;
    }

    private static bool MythicDraw(MythicFormPower __instance, Player player, PlayerChoiceContext choiceContext, ICombatState combatState, ref Task __result)
    {
        __result = DrawTarot(__instance, player, combatState);
        return false;
    }

    private static async Task DrawTarot(MythicFormPower power, Player player, ICombatState combatState)
    {
        if (player != power.Owner.Player) return;

        int upgraded = UpgradedTarot.TryGetValue(power, out var state) ? state.Count : 0;
        for (int i = 0; i < power.Amount; i++)
        {
            var model = player.RunState.Rng.CombatCardSelection.NextItem(TarotCards.All.Where(c => c.IsAllowedInRun(player.RunState)));
            if (model == null) continue;
            var card = combatState.CreateCard(model, player);
            if (i < upgraded && card.IsUpgradable) CardCmd.Upgrade(card);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }

    private static void RepeatKi(KiVersePower __instance, CardModel card, int playCount, ref int __result)
    {
        if (card.Owner.Creature == __instance.Owner && __result == playCount && card.Tags.Contains(CardTag.Ki))
            __result++;
    }

    private static bool QuietusArrow(Creature target, ArrowSlot arrowSlot, AttackCommand attackCommand, PlayerChoiceContext context, ref Task __result)
    {
        if (target.IsDead || arrowSlot.owner.Creature.GetPower<QuietusPower>() is not { } quietus) return true;
        // The destroyed arrow stays unavailable, with no impale attached to revive it.
        __result = ResolveQuietusShot(quietus, () => attackCommand.Execute(context));
        return false;
    }

    private static bool QuietusArrowCallback(Creature target, ArrowSlot arrowSlot, Func<Task>? actionToPerform,
        CardModel? card, ref Task __result)
    {
        if (target.IsDead || card?.Tags.Contains(CardTag.Shoot) != true ||
            arrowSlot.owner.Creature.GetPower<QuietusPower>() is not { } quietus) return true;
        __result = ResolveQuietusShot(quietus, actionToPerform);
        return false;
    }

    private static async Task ResolveQuietusShot(QuietusPower quietus, Func<Task>? shoot)
    {
        if (shoot != null) await shoot();
        if (quietus.Owner.Powers.Contains(quietus)) await PowerCmd.Remove(quietus);
    }

    private static void RemoveOptimism(ref CardModel[] __result) =>
        __result = __result.Where(card => card is not Optimism).ToArray();

}
