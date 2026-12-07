using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;

namespace FoolRollback;

public abstract class DiyFoolCard : CardModel
{
    protected DiyFoolCard(int cost, CardType type, CardRarity rarity, TargetType target, bool showInLibrary = true)
        : base(cost, type, rarity, target, showInLibrary) { }

    public abstract int ArtNumber { get; }
    public override CardPoolModel Pool => ModelDb.CardPool<FoolCardPool>();
    public override string PortraitPath => MissingPortraitPath;
    public override string BetaPortraitPath => MissingPortraitPath;
}

public sealed class DiyDrawbow : DiyFoolCard
{
    public DiyDrawbow() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }
    public override int ArtNumber => 1;
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Wah };
    protected override IEnumerable<string> ExtraRunAssetPaths => NWahVfx.AssetPaths;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[]
    {
        HoverTipFactory.FromPower<ImpaledPower>(), HoverTipFactory.FromCard<DiyStrayShot>(IsUpgraded)
    };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(2, ValueProp.Move), new HitCountVar(3)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        // A killing blow can return an impaled Arrow before this card finishes.
        var wasImpaled = ArrowCmd.CreatureIsImpaledByArrow(target);
        await MelodyCmd.PlayMelodyVfx(Owner.Creature, CardTag.Wah);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .WithHitCount(DynamicVars.HitCount.IntValue).OnlyPlayAnimOnce()
            .FromCard(this, play).Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(context);
        if (!wasImpaled) return;

        var shot = CombatState!.CreateCard<DiyStrayShot>(Owner);
        if (IsUpgraded) CardCmd.Upgrade(shot);
        await CardPileCmd.AddGeneratedCardToCombat(shot, PileType.Hand, Owner);
    }
}

public sealed class DiyStrayShot : DiyFoolCard
{
    public DiyStrayShot() : base(0, CardType.Attack, CardRarity.Token, TargetType.AnyEnemy, false) { }
    public override int ArtNumber => 2;
    public override CardPoolModel Pool => ModelDb.CardPool<ColorlessCardPool>();
    public override bool CanBeGeneratedInCombat => false;
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Shoot };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { ArrowHoverTip };
    protected override bool ShouldGlowRedInternal => !ArrowCmd.PlayerHasAnyArrows(Owner);
    protected override IEnumerable<DynamicVar> CanonicalVars => new[]
    {
        new DamageVar(6, ValueProp.Move | ValueProp.FromArrow)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromArrow().FromCard(this, play)
            .Targeting(target)
            .WithAttackerAnim(Fool.GetShootBowAnimIfApplicable(Owner.Character), Fool.GetShootBowDelayIfApplicable(Owner.Character))
            .WithAttackerFx(null, "event:/sfx/characters/fool/fool_shot")
            .WithHitFx("vfx/vfx_attack_slash");
        await ArrowCmd.ShootArrowAtTarget(target, Owner, attack, context);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

public sealed class DiyTaunt : DiyFoolCard
{
    public DiyTaunt() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }
    public override int ArtNumber => 3;
    public override bool GainsBlock => true;
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Cho };
    protected override IEnumerable<string> ExtraRunAssetPaths => NChoVfx.AssetPaths;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[]
    {
        HoverTipFactory.FromPower<StretchPower>(), HoverTipFactory.FromPower<AimPower>()
    };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new BlockVar(5, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MelodyCmd.PlayMelodyVfx(Owner.Creature, CardTag.Cho);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        var used = DiyMechanics.StretchUsed(this, play);
        if (used > 0)
            await PowerCmd.Apply<AimPower>(context, Owner.Creature, used, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

public sealed class DiyHeartwall : DiyFoolCard
{
    public DiyHeartwall() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }
    public override int ArtNumber => 4;
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.FromCard<Sadness>() };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new CardsVar(2), new BlockVar(4, ValueProp.Move)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1, DynamicVars.Cards.IntValue)
        {
            RequireManualConfirmation = true
        };
        var selected = await CardSelectCmd.FromHand(context, Owner, prefs, card => card.IsTransformable, this);
        foreach (var card in selected.ToArray())
            await CardCmd.TransformTo<Sadness>(card);

        var amount = PileType.Hand.GetPile(Owner).Cards.Count(card => card is Sadness) * DynamicVars.Block.BaseValue;
        if (amount > 0)
            await CreatureCmd.GainBlock(Owner.Creature, amount, ValueProp.Move, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(1);
    }
}

public sealed class DiyDiviningStrike : DiyFoolCard
{
    public DiyDiviningStrike() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }
    public override int ArtNumber => 5;
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.Static(StaticHoverTip.Tarot) };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new DamageVar(8, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var target = play.Target ?? throw new ArgumentNullException(nameof(play.Target));
        var hits = ResolveEnergyXValue();
        if (hits <= 0) return;

        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits)
            .FromCard(this, play).Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(context);
        if (!attack.Results.SelectMany(results => results).Any(result => result.Receiver == target && result.WasTargetKilled))
            return;

        var tarot = Owner.RunState.Rng.CombatCardSelection.NextItem(TarotCards.All.Where(card => card.IsAllowedInRun(Owner.RunState)));
        if (tarot != null) await CardPileCmd.AddGeneratedCardToCombat(CombatState!.CreateCard(tarot, Owner), PileType.Hand, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

public sealed class DiyRiver : DiyFoolCard
{
    public DiyRiver() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self) { }
    public override int ArtNumber => 6;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.FromCard<Sadness>() };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new EnergyVar(1) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play) =>
        await PowerCmd.Apply<DiyRiverPower>(context, Owner.Creature, DynamicVars.Energy.BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}

public sealed class DiyWahChoKi : DiyFoolCard
{
    public DiyWahChoKi() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }
    public override int ArtNumber => 7;
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Wah, CardTag.Cho, CardTag.Ki };
    protected override IEnumerable<string> ExtraRunAssetPaths =>
        NWahVfx.AssetPaths.Concat(NChoVfx.AssetPaths).Concat(NKiVfx.AssetPaths);
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[]
    {
        HoverTipFactory.FromPower<StretchPower>(), HoverTipFactory.FromPower<AimPower>()
    };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<StretchPower>(9), new PowerVar<AimPower>(9), new CardsVar(1)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        await MelodyCmd.PlayMelodyVfx(creature, CardTag.Wah);
        await MelodyCmd.PlayMelodyVfx(creature, CardTag.Cho);
        await MelodyCmd.PlayMelodyVfx(creature, CardTag.Ki);
        await PowerCmd.Apply<StretchPower>(context, creature, DynamicVars["StretchPower"].BaseValue, creature, this);
        await PowerCmd.Apply<AimPower>(context, creature, DynamicVars["AimPower"].BaseValue, creature, this);
        await PowerCmd.Apply<DrawCardsNextTurnPower>(context, creature, DynamicVars.Cards.BaseValue, creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["StretchPower"].UpgradeValueBy(3);
        DynamicVars["AimPower"].UpgradeValueBy(3);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}

public sealed class DiyChant : DiyFoolCard
{
    public DiyChant() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }
    public override int ArtNumber => 8;
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.Static(StaticHoverTip.Tarot) };
    protected override bool ShouldGlowGoldInternal => MelodyCmd.MelodiesThisTurn(Owner) == 3;

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        if (MelodyCmd.MelodiesThisTurn(Owner) != 3) return;

        var combat = CombatState!;
        var available = TarotCards.All.Where(card => card.IsAllowedInRun(Owner.RunState)).ToList();
        var choices = new List<CardModel>(3);
        while (available.Count > 0 && choices.Count < 3)
        {
            var tarot = Owner.RunState.Rng.CombatCardSelection.NextItem(available)!;
            available.Remove(tarot);
            choices.Add(combat.CreateCard(tarot, Owner));
        }
        if (choices.Count == 0) return;

        CardModel? chosen = null;
        try
        {
            var prefs = new CardSelectorPrefs(new LocString("cards", Id.Entry + ".selectionPrompt"), 1);
            chosen = (await CardSelectCmd.FromSimpleGrid(context, choices, Owner, prefs)).FirstOrDefault();
            if (chosen != null)
                await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
        }
        finally
        {
            foreach (var option in choices)
                if (option.Pile == null)
                    combat.RemoveCard(option);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

public sealed class DiyBorrowedArrow : DiyFoolCard
{
    public DiyBorrowedArrow() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }
    public override int ArtNumber => 9;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { ArrowHoverTip, HoverTipFactory.FromPower<AimPower>() };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new PowerVar<AimPower>(8) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        await PowerCmd.Apply<AimPower>(context, creature, DynamicVars["AimPower"].BaseValue, creature, this);
        await DiyMechanics.GainTemporaryArrow(context, this);
    }

    protected override void OnUpgrade() => DynamicVars["AimPower"].UpgradeValueBy(4);
}

public sealed class DiyPrelude : DiyFoolCard
{
    public DiyPrelude() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }
    public override int ArtNumber => 10;
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Ki };
    protected override IEnumerable<string> ExtraRunAssetPaths => NKiVfx.AssetPaths;
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new CardsVar(1) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await MelodyCmd.PlayMelodyVfx(Owner.Creature, CardTag.Ki);
        await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);
        var prefs = new CardSelectorPrefs(new LocString("cards", Id.Entry + ".selectionPrompt"), 1);
        var chosen = (await CardSelectCmd.FromHand(context, Owner, prefs,
            card => card.Type is CardType.Attack or CardType.Skill, this)).FirstOrDefault();
        if (chosen != null) DiyMechanics.MarkPrelude(chosen);
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

public sealed class DiyBittersweet : DiyFoolCard
{
    public DiyBittersweet() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }
    public override int ArtNumber => 11;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[]
    {
        HoverTipFactory.FromCard<Sadness>(), HoverTipFactory.FromCard<Joy>()
    };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new CardsVar(3), new DynamicVar("Sadness", 3)
    };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        var combat = CombatState!;
        await CardPileCmd.Draw(context, DynamicVars.Cards.BaseValue, Owner);
        var sadness = Enumerable.Range(0, DynamicVars["Sadness"].IntValue).Select(_ => combat.CreateCard<Sadness>(Owner)).ToArray();
        await CardPileCmd.AddGeneratedCardsToCombat(sadness, PileType.Hand, Owner);
        await PowerCmd.Apply<DiyBittersweetPower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}

public sealed class DiyForesee : DiyFoolCard
{
    public DiyForesee() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }
    public override int ArtNumber => 12;
    public override bool GainsBlock => true;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.FromCard<Sadness>() };
    protected override IEnumerable<DynamicVar> CanonicalVars => new[] { new BlockVar(6, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        var creature = Owner.Creature;
        await CreatureCmd.GainBlock(creature, DynamicVars.Block, play);
        await CardPileCmd.AddGeneratedCardToCombat(CombatState!.CreateCard<Sadness>(Owner), PileType.Hand, Owner);
        await PowerCmd.Apply<DiyForeseePower>(context, creature, 1, creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
