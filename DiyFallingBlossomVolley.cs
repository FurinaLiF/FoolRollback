using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.ValueProps;

namespace FoolRollback;

public sealed class DiyFallingBlossomVolley : DiyFoolCard
{
    public DiyFallingBlossomVolley() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    public override int ArtNumber => 14;
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Shoot };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { ArrowHoverTip, HoverTipFactory.FromCard<Sadness>() };
    protected override bool ShouldGlowRedInternal => !ArrowCmd.PlayerHasAnyArrows(Owner);
    protected override IEnumerable<DynamicVar> CanonicalVars => new[]
    {
        new DamageVar(9, ValueProp.Move | ValueProp.FromArrow)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        var owner = Owner;
        if (target.IsDead || !ArrowCmd.PlayerHasAnyArrows(owner)) return;

        int hitCount = 1;
        foreach (var sadness in PileType.Hand.GetPile(owner).Cards.OfType<Sadness>().ToArray())
        {
            if (sadness.Pile?.Type == PileType.Hand && (await CardCmd.Exhaust(context, sadness))?.success == true)
                hitCount++;
        }

        if (target.IsDead || CombatManager.Instance.IsOverOrEnding) return;
        var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hitCount).OnlyPlayAnimOnce()
            .FromArrow().FromCard(this, play).Targeting(target)
            .WithAttackerAnim(Fool.GetShootBowAnimIfApplicable(owner.Character), Fool.GetShootBowDelayIfApplicable(owner.Character))
            .WithAttackerFx(null, "event:/sfx/characters/fool/fool_shot").WithHitFx("vfx/vfx_attack_slash");
        await ArrowCmd.ShootArrowAtTarget(target, owner, attack, context);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
