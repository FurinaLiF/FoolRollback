using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace FoolRollback;

public sealed class DiyVibratingString : DiyFoolCard
{
    public DiyVibratingString() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    public override int ArtNumber => 13;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { ArrowHoverTip };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new CardsVar(1) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        await PowerCmd.Apply<DiyVibratingStringPower>(context, Owner.Creature, DynamicVars.Cards.BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
