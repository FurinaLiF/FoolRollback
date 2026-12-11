using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace FoolRollback;

public sealed class DiyBadJoke : DiyFoolCard
{
    public DiyBadJoke() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    public override int ArtNumber => 15;
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new DamageVar(4, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.FromCard<Sadness>() };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .Targeting(target).WithHitFx("vfx/vfx_attack_blunt").Execute(context);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Exhaust);

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || CombatManager.Instance.IsEnding || Pile is not { IsCombatPile: true } source)
            return;

        var hand = player.PlayerCombatState!.Hand;
        var candidates = hand.Cards.OfType<Sadness>().ToArray();
        if (candidates.Length == 0)
            return;

        var sadness = player.RunState.Rng.CombatCardSelection.NextItem(candidates)!;
        var sourceIndex = source.Cards.IndexOf(this);
        var handIndex = hand.Cards.IndexOf(sadness);
        var samePile = source == hand;

        // Remove both cards first so the swap also works in a full hand and keeps the exact pile indices.
        source.RemoveInternal(this, silent: samePile);
        hand.RemoveInternal(sadness, silent: samePile);
        if (samePile && sourceIndex < handIndex)
        {
            hand.AddInternal(sadness, sourceIndex, silent: true);
            hand.AddInternal(this, handIndex, silent: true);
        }
        else
        {
            hand.AddInternal(this, handIndex, silent: samePile);
            source.AddInternal(sadness, sourceIndex, silent: samePile);
        }

        if (samePile)
            hand.InvokeContentsChanged();

        // Local animation can finish, stop, or be absent without affecting the replicated pile-change hooks.
        var presentation = TaskHelper.RunSafely(PresentSwap(player, sadness, hand, source));

        if (!samePile)
        {
            await Hook.AfterCardChangedPiles(player.RunState, CombatState, sadness, PileType.Hand, null);
            await Hook.AfterCardChangedPiles(player.RunState, CombatState, this, source.Type, null);
        }
        // Finish presentation before the next turn-start hook can animate the same cards.
        try
        {
            await presentation;
        }
        catch (Exception)
        {
            // RunSafely has already logged animation errors. They must not abort the turn.
        }
    }

    private async Task PresentSwap(Player player, Sadness sadness, CardPile hand, CardPile source)
    {
        if (!LocalContext.IsMe(player) || NCombatRoom.Instance is not { } room)
            return;

        if (source != hand)
        {
            var (tween, _) = CardPileCmd.GetTweenForCardsChangingPiles(new[]
            {
                new CardPileAddResult { success = true, cardAdded = sadness, oldPile = hand, targetPile = source.Type },
                new CardPileAddResult { success = true, cardAdded = this, oldPile = source, targetPile = PileType.Hand }
            }, fromSilentAdd: false);
            if (tween != null)
            {
                tween.Play();
                if (await tween.AwaitFinished(room) != TweenOutcome.Finished)
                    return;
            }
        }

        if (room.Ui.Hand is { } handUi)
        {
            // The native transfer animation appends hand visuals. Restore the model's swap order.
            int index = 0;
            foreach (var card in hand.Cards)
            {
                if (handUi.GetCardHolder(card) is { } holder && holder.GetParent() == handUi.CardHolderContainer)
                    handUi.CardHolderContainer.MoveChild(holder, index++);
            }
            handUi.ForceRefreshCardIndices();
        }

    }
}
