using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.ValueProps;

namespace FoolRollback;

public sealed class RollbackRapidShot() : CardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override CardPoolModel Pool => ModelDb.CardPool<FoolCardPool>();
    public override string PortraitPath => ModelDb.Card<TwinShot>().PortraitPath;
    public override string BetaPortraitPath => ModelDb.Card<TwinShot>().BetaPortraitPath;
    protected override string PortraitPngPath => ImageHelper.GetImagePath("packed/card_portraits/fool/twin_shot.png");
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Shoot };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { ArrowHoverTip };
    protected override bool ShouldGlowRedInternal => !ArrowCmd.PlayerHasAnyArrows(Owner);
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(3, ValueProp.Move | ValueProp.FromArrow),
        new HitCountVar(3)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        var character = Owner.Character;
        var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars.HitCount.IntValue)
            .OnlyPlayAnimOnce().FromArrow().FromCard(this, play).Targeting(target)
            .WithAttackerAnim(Fool.GetShootBowAnimIfApplicable(character), Fool.GetShootBowDelayIfApplicable(character))
            .WithAttackerFx(null, "event:/sfx/characters/fool/fool_shot").WithHitFx("vfx/vfx_attack_slash");
        await ArrowCmd.ShootArrowAtTarget(target, Owner, attack, context);
    }

    protected override void OnUpgrade() => DynamicVars.HitCount.UpgradeValueBy(1);
}
