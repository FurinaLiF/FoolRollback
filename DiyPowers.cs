using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.FoolArrows;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace FoolRollback;

public sealed class DiyRiverPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player == Owner.Player && DiyMechanics.OpeningSadnessIncreased(player))
        {
            Flash();
            await PlayerCmd.GainEnergy(Amount, player);
        }
    }
}

public sealed class DiyBorrowedArrowPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override object InitInternalData() => new List<ArrowSlot>();

    internal void Track(ArrowSlot arrow) => GetInternalData<List<ArrowSlot>>().Add(arrow);

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (Owner.Player?.PlayerCombatState is not { } combat || !participants.Contains(Owner))
            return;

        await DiyMechanics.ExpireTemporaryArrows(combat, CombatState, GetInternalData<List<ArrowSlot>>());
        await PowerCmd.Remove(this);
    }
}

public sealed class DiyBittersweetPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override Task AfterCardChangedPilesLate(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (card is Sadness && card.Owner == Owner.Player &&
            oldPileType != PileType.Discard && card.Pile?.Type == PileType.Discard)
        {
            Flash();
            return CardCmd.TransformTo<Joy>(card);
        }
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}

public sealed class DiyForeseePower : PowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task BeforeHandDrawLate(Player player, PlayerChoiceContext choiceContext, ICombatState combatState)
    {
        if (player != Owner.Player)
            return;

        var instances = Amount;
        Flash();
        await PowerCmd.Remove(this);
        for (var i = 0; i < instances; i++)
        {
            var candidates = PileType.Draw.GetPile(player).Cards.Take(DiyMechanics.CountSadness(player)).ToArray();
            if (candidates.Length == 0)
                break;

            var prefs = new CardSelectorPrefs(new LocString("powers", DiyPowerText.ForeseePrompt), 0, candidates.Length);
            var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, candidates, player, prefs)).ToHashSet();
            await CardCmd.Discard(choiceContext, candidates.Where(selected.Contains));
        }
    }
}

internal static class DiyPowerText
{
    internal static readonly string ForeseePrompt = ModelDb.GetId<DiyForeseePower>().Entry + ".selectionScreenPrompt";

    private static readonly Dictionary<string, (string English, string Chinese)> Entries = new()
    {
        [ModelDb.GetId<DiyRiverPower>().Entry + ".title"] = ("River of Sorrows", "逆流成河"),
        [ModelDb.GetId<DiyRiverPower>().Entry + ".description"] = ("Gain Energy at the start of your turn if you have more Sadness in hand than at the start of your previous turn.", "回合开始时，若手牌里的悲伤比上回合开始时多，获得能量。"),
        [ModelDb.GetId<DiyRiverPower>().Entry + ".smartDescription"] = ("Gain {Amount} Energy at the start of your turn if you have more Sadness in hand than at the start of your previous turn.", "回合开始时，若手牌里的悲伤比上回合开始时多，获得{Amount}点能量。"),
        [ModelDb.GetId<DiyBorrowedArrowPower>().Entry + ".title"] = ("Borrowed Arrow", "借箭"),
        [ModelDb.GetId<DiyBorrowedArrowPower>().Entry + ".description"] = ("Your extra Arrows expire at the end of your turn.", "额外的箭矢会在回合结束时消失。"),
        [ModelDb.GetId<DiyBittersweetPower>().Entry + ".title"] = ("Bittersweet", "悲喜交加"),
        [ModelDb.GetId<DiyBittersweetPower>().Entry + ".description"] = ("This turn, Sadness turns into Joy when it enters your discard pile.", "本回合，进入你弃牌堆的悲伤会变成喜悦。"),
        [ModelDb.GetId<DiyForeseePower>().Entry + ".title"] = ("Foresee", "预见"),
        [ModelDb.GetId<DiyForeseePower>().Entry + ".description"] = ("Before your next hand draw, look at the top card of your draw pile for each Sadness in your hand. Discard any number of those cards.", "下回合抽牌前，查看抽牌堆顶等同于手牌中悲伤数量的牌。你可以弃掉其中任意张牌。"),
        [ForeseePrompt] = ("Foresee: choose any cards to discard.", "预见：从这些牌中选择任意张弃掉。"),
        [ModelDb.GetId<DiyVibratingStringPower>().Entry + ".title"] = ("Vibrating String", "振弦"),
        [ModelDb.GetId<DiyVibratingStringPower>().Entry + ".description"] = ("Draw cards whenever the number of Arrows you have available changes.", "每当你的可用箭矢数量发生变化时，抽牌。"),
        [ModelDb.GetId<DiyVibratingStringPower>().Entry + ".smartDescription"] = ("Draw {Amount} {Amount:plural:card|cards} whenever the number of Arrows you have available changes.", "每当你的可用箭矢数量发生变化时，抽{Amount}张牌。")
    };

    internal static string? Get(string key, string locale) =>
        Entries.TryGetValue(key, out var text) ? (locale == "zhs" ? text.Chinese : text.English) : null;
}
