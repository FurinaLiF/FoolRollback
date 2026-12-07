using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;

namespace FoolRollback;

internal static class DiyCardText
{
    private static readonly Dictionary<string, (string English, string Chinese)> Entries = new(StringComparer.Ordinal)
    {
        [Key<DiyDrawbow>("title")] = ("Wah Drawbow", "哇 拉弓"),
        [Key<DiyDrawbow>("description")] = (
            "Deal {Damage:diff()} damage {HitCount:diff()} times. If the enemy is [gold]Impaled[/gold], add a {IfUpgraded:show:[gold]Stray Shot+[/gold]|[gold]Stray Shot[/gold]} to your [gold]Hand[/gold].",
            "造成{Damage:diff()}点伤害{HitCount:diff()}次。如果敌人处于[gold]扎穿[/gold]状态，将一张{IfUpgraded:show:[gold]胡乱射击+[/gold]|[gold]胡乱射击[/gold]}加入你的[gold]手牌[/gold]。"),
        [Key<DiyStrayShot>("title")] = ("Stray Shot", "胡乱射击"),
        [Key<DiyStrayShot>("description")] = (
            "[gold]Shoot[/gold] an [gold]Arrow[/gold] for {Damage:diff()} damage.",
            "[gold]发射[/gold]一支[gold]箭矢[/gold]，造成{Damage:diff()}点伤害。"),
        [Key<DiyTaunt>("title")] = ("Cho Taunt", "啾 叫嚣"),
        [Key<DiyTaunt>("description")] = (
            "Gain {Block:diff()} [gold]Block[/gold]. Gain [gold]Aim[/gold] equal to the [gold]Stretch[/gold] this card consumes.",
            "获得{Block:diff()}点[gold]格挡[/gold]。获得相当于这张牌所消耗[gold]拉伸[/gold]的[gold]瞄准[/gold]。"),
        [Key<DiyHeartwall>("title")] = ("Heartwall", "心之壁"),
        [Key<DiyHeartwall>("description")] = (
            "Transform at least 1 and up to {Cards:diff()} cards in your [gold]Hand[/gold] into [gold]Sadness[/gold]. Gain {Block:diff()} [gold]Block[/gold] for every [gold]Sadness[/gold] in your [gold]Hand[/gold].",
            "将至少1张至多{Cards:diff()}张手牌变化为[gold]悲伤[/gold]。你的手牌中每有1张[gold]悲伤[/gold]，获得{Block:diff()}点[gold]格挡[/gold]。"),
        [Key<DiyDiviningStrike>("title")] = ("Divining Strike", "占卜打击"),
        [Key<DiyDiviningStrike>("description")] = (
            "Deal {Damage:diff()} damage X times. If this kills an enemy, add one random [gold]Tarot[/gold] to your [gold]Hand[/gold].",
            "造成{Damage:diff()}点伤害X次。如果这张牌杀死了一个敌人，将一张随机的[gold]塔罗牌[/gold]加入你的[gold]手牌[/gold]。"),
        [Key<DiyRiver>("title")] = ("A River of Tears", "逆流成河"),
        [Key<DiyRiver>("description")] = (
            "At the start of your turn, if you have more [gold]Sadness[/gold] in hand than you did at the start of your previous turn, gain {Energy:energyIcons()}.",
            "回合开始时，如果你手牌中的[gold]悲伤[/gold]比上回合开始时多，获得{Energy:energyIcons()}。"),
        [Key<DiyWahChoKi>("title")] = ("Wah Cho Ki", "哇啾叽"),
        [Key<DiyWahChoKi>("description")] = (
            "Gain {StretchPower:diff()} [gold]Stretch[/gold].\nGain {AimPower:diff()} [gold]Aim[/gold].\nNext turn, draw {Cards:diff()}.",
            "获得{StretchPower:diff()}点[gold]拉伸[/gold]。\n获得{AimPower:diff()}点[gold]瞄准[/gold]。\n下回合抽{Cards:diff()}张牌。"),
        [Key<DiyChant>("title")] = ("Chant", "传颂"),
        [Key<DiyChant>("description")] = (
            "If you have all three [gold]Melodies[/gold], choose 1 of 3 random [gold]Tarot[/gold] cards to add to your [gold]Hand[/gold].",
            "如果你拥有所有[gold]旋律[/gold]，从3张随机的[gold]塔罗牌[/gold]中选择1张加入你的[gold]手牌[/gold]。"),
        [Key<DiyChant>("selectionPrompt")] = ("Choose a Tarot to add to your hand.", "选择一张塔罗牌加入你的手牌。"),
        [Key<DiyBorrowedArrow>("title")] = ("Borrowed Arrow", "借箭"),
        [Key<DiyBorrowedArrow>("description")] = (
            "Gain {AimPower:diff()} [gold]Aim[/gold]. Gain an extra [gold]Arrow[/gold] this turn.",
            "获得{AimPower:diff()}点[gold]瞄准[/gold]。在本回合获得一支额外[gold]箭矢[/gold]。"),
        [Key<DiyPrelude>("title")] = ("Ki Prelude", "叽 前奏"),
        [Key<DiyPrelude>("description")] = (
            "Draw {Cards:diff()}. Choose an Attack or Skill in your [gold]Hand[/gold]. It becomes [gold]Wah Wah Cho Cho[/gold] for this combat.",
            "抽{Cards:diff()}张牌。选择手牌中的一张攻击牌或技能牌，在本场战斗中使其名称变为[gold]哇哇啾啾[/gold]。"),
        [Key<DiyPrelude>("selectionPrompt")] = ("Choose an Attack or Skill to rename for this combat.", "选择一张攻击牌或技能牌，在本场战斗中改变其名称。"),
        [Key<DiyBittersweet>("title")] = ("Bittersweet", "悲喜交加"),
        [Key<DiyBittersweet>("description")] = (
            "Draw {Cards:diff()}. Add {Sadness:diff()} [gold]Sadness[/gold] to your [gold]Hand[/gold]. Until the end of this turn, [gold]Sadness[/gold] that enters your [gold]Discard Pile[/gold] transforms into [gold]Joy[/gold].",
            "抽{Cards:diff()}张牌，将{Sadness:diff()}张[gold]悲伤[/gold]加入你的[gold]手牌[/gold]。\n直到回合结束，进入[gold]弃牌堆[/gold]的[gold]悲伤[/gold]会变化为[gold]喜悦[/gold]。"),
        [Key<DiyForesee>("title")] = ("Foresee", "生于忧患"),
        [Key<DiyForesee>("description")] = (
            "Gain {Block:diff()} [gold]Block[/gold]. Add 1 [gold]Sadness[/gold] to your [gold]Hand[/gold]. Before drawing next turn, [gold]Scry[/gold] 1 for each [gold]Sadness[/gold] in your hand.\n(Inspect that many cards from the top of your Draw Pile. You may discard any of them.)",
            "获得{Block:diff()}点[gold]格挡[/gold]，将1张[gold]悲伤[/gold]加入你的[gold]手牌[/gold]。\n下回合开始抽牌前，[gold]预见[/gold]相当于你手牌中[gold]悲伤[/gold]的数量。\n（查看抽牌堆顶等量的牌，可任意弃掉其中的牌。）"),
        [Key<DiyVibratingString>("title")] = ("Vibrating String", "振弦"),
        [Key<DiyVibratingString>("description")] = (
            "Whenever the number of [gold]Arrows[/gold] you have available changes, draw {Cards:diff()} {Cards:plural:card|cards}.",
            "每当你的可用[gold]箭矢[/gold]数量发生变化时，抽{Cards:diff()}张牌。")
    };

    private static string Key<T>(string suffix) where T : CardModel => ModelDb.GetEntry(typeof(T)) + "." + suffix;

    public static string? Get(string key, string locale) =>
        Entries.TryGetValue(key, out var text) ? (locale == "zhs" ? text.Chinese : text.English) : null;
}
