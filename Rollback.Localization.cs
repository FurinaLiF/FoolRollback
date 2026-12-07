using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;

namespace FoolRollback;

public static partial class FoolRollbackMod
{
    private static readonly Dictionary<string, (string English, string Chinese)> CardText = new()
    {
        ["GROWTH.description"] = ("Exhaust every Sadness in your hand. Each one gives you {StretchPower:diff()} Stretch.", "消耗手牌中的所有悲伤。每消耗一张，获得{StretchPower:diff()}点拉伸。"),
        ["ARROW_STAB.description"] = ("Deal {Damage:diff()} damage. If you have an Arrow available, take a card with Shoot from your discard pile into your hand.", "造成{Damage:diff()}点伤害。若有可用箭矢，将弃牌堆中一张能发射箭矢的牌移入手牌。"),
        ["ARROW_STAB.rollbackPrompt"] = ("Choose a card with Shoot to return to your hand.", "选择一张能发射箭矢的牌移入手牌。"),
        ["TUNE.description"] = ("When your turn ends with a Ki Melody, make your next card cost 0 Energy.", "回合结束时，若你拥有叽旋律，你接下来打出的牌耗能变为0。"),
        ["TWIN_SHOT.title"] = ("Rapid Shot", "速射"),
        ["TWIN_SHOT.description"] = ("Shoot one Arrow for {HitCount:diff()} hits, each dealing {Damage:diff()} damage.", "发射一支箭矢，命中{HitCount:diff()}次，每次造成{Damage:diff()}点伤害。"),
        ["MYTHIC_FORM.description"] = ("At the start of each turn, put a random {IfUpgraded:show:upgraded Tarot|Tarot} into your hand.", "每回合开始时，将一张随机{IfUpgraded:show:已升级的塔罗牌|塔罗牌}加入手牌。"),
        ["WAH_SYMPHONY.description"] = ("Deal {CalculatedDamage:diff()} damage to all enemies. Each of your cards with Wah, Cho or Ki adds {ExtraDamage:diff()} damage.", "对所有敌人造成{CalculatedDamage:diff()}点伤害。你的每张「哇」「啾」或「叽」牌额外增加{ExtraDamage:diff()}点伤害。"),
        ["RECALL.description"] = ("If the enemy is impaled by your Arrow, dislodge it and return a card from your discard pile to your hand.", "如果敌人被你的箭矢扎穿，使箭矢松脱，并将弃牌堆中的一张牌移回你的手牌。"),
        ["CHO_CHORUS.description"] = ("Gain {Block:diff()} Block. Play all Wah and Ki cards in your hand. For each card played this way, gain 1 Energy and draw a card.", "获得{Block:diff()}点格挡。打出手牌中的所有「哇」和「叽」牌。每如此打出一张牌，获得1点能量并抽1张牌。"),
        ["BLOSSOM_SHOT.description"] = ("Shoot one Arrow for {Damage:diff()} damage. Exhaust every Sadness in your hand to add one hit per Sadness exhausted.", "发射一支箭矢，造成{Damage:diff()}点伤害。消耗手牌中的所有悲伤，每如此消耗一张牌，额外造成一次伤害。"),
        ["RECALL.rollbackPrompt"] = ("Choose a card to return to your hand.", "选择一张牌移回你的手牌。"),
        ["HARMONIC_SHIELD.description"] = ("Gain {CalculationBase:diff()} [gold]Block[/gold]. Each [gold]Melody[/gold] gives you {CalculationExtra:diff()} more [gold]Block[/gold].", "获得{CalculationBase:diff()}点[gold]格挡[/gold]。\n你每有一种[gold]旋律[/gold]，额外获得{CalculationExtra:diff()}点[gold]格挡[/gold]。"),
        ["WAH_KI.description"] = ("Strike twice for {Damage:diff()} damage per hit. Next turn, gain 1 Energy and draw a card.", "攻击两次，每次造成{Damage:diff()}点伤害。下回合获得1点能量并抽1张牌。"),
        ["QUIETUS.description"] = ("This turn, your next Shot deals triple damage and destroys the Arrow it uses.", "本回合，你的下一次[gold]射击[/gold]造成3倍伤害，并摧毁发射的[gold]箭矢[/gold]。"),
        ["BLOSSOM_SHOT.title"] = ("Falling Blossom Volley", "落花齐射"),
        ["ALL_IS_WELL.description"] = ("Gain {CalculationBase:diff()} Block plus {CalculationExtra:diff()} for every Sadness you generated this combat.{InCombat:\n(Total: {CalculatedBlock:diff()} Block.)|}", "获得{CalculationBase:diff()}点[gold]格挡[/gold]。你在本场战斗中每生成过一张[gold]悲伤[/gold]，额外获得{CalculationExtra:diff()}点[gold]格挡[/gold]。{InCombat:\n（共获得{CalculatedBlock:diff()}点格挡。）|}"),
        ["SORROWFUL_STRIKE.description"] = ("Deal {Damage:diff()} damage. Add {Cards:diff()} Sadness to your hand.", "造成{Damage:diff()}点伤害。\n将{Cards:diff()}张[gold]悲伤[/gold]加入你的[gold]手牌[/gold]。"),
        ["KI_VERSE.description"] = ("This turn, replay the next {KiVersePower:diff()} Wah, Cho or Ki cards you play once each.", "本回合接下来打出的{KiVersePower:diff()}张「哇」「啾」或「叽」牌各额外打出一次。"),
        ["THE_HIEROPHANT.description"] = ("Put {Cards:diff()} random Colorless cards into your hand and give each a 1 Energy discount for the turn.", "将{Cards:diff()}张随机无色牌加入手牌。这些牌本回合的能量费用减少1。"),
        ["THE_SUN.description"] = ("Draw {Cards:diff()} cards and gain {Energy:energyIcons()}. Put one Soot into your discard pile.", "抽{Cards:diff()}张牌，获得{Energy:energyIcons()}，将一张煤灰加入弃牌堆。")
    };

    private static readonly Dictionary<string, (string English, string Chinese)> PowerText = new()
    {
        ["TUNE_POWER.description"] = ("End your turn with a Ki Melody to make your next card free.", "若回合结束时拥有叽旋律，接下来打出的牌耗能变为0。"),
        ["TUNE_POWER.smartDescription"] = ("End your turn with a Ki Melody to make your next {Amount} cards free.", "若回合结束时拥有叽旋律，接下来打出的{Amount}张牌耗能变为0。"),
        ["QUIETUS_POWER.description"] = ("Your next Shot this turn deals triple damage and destroys its Arrow.", "本回合的下一次射击造成3倍伤害，并摧毁该箭矢。"),
        ["QUIETUS_POWER.smartDescription"] = ("Your next Shot this turn deals {Amount} times its damage and destroys its Arrow.", "本回合的下一次射击造成{Amount}倍伤害，并摧毁该箭矢。"),
        ["KI_VERSE_POWER.description"] = ("Replay your next Wah, Cho or Ki card this turn once.", "本回合你打出的下一张「哇」「啾」或「叽」牌会额外打出一次。"),
        ["KI_VERSE_POWER.smartDescription"] = ("This turn, replay your next {Amount} Wah, Cho or Ki cards once each.", "本回合接下来打出的{Amount}张「哇」「啾」或「叽」牌各额外打出一次。"),
        ["MYTHIC_FORM_POWER.description"] = ("Put a random Tarot into your hand when your turn begins. Mythic Form+ makes its Tarot upgraded.", "回合开始时将一张随机塔罗牌加入手牌。神话形态+生成已升级的塔罗牌。"),
        ["MYTHIC_FORM_POWER.smartDescription"] = ("Put {Amount} random Tarot cards into your hand when your turn begins. Mythic Form+ makes its Tarot upgraded.", "回合开始时将{Amount}张随机塔罗牌加入手牌。神话形态+生成已升级的塔罗牌。"),
    };

    private static void PatchLocalization(Harmony harmony)
    {
        Patch(harmony, typeof(LocTable), nameof(LocTable.GetRawText), prefix: nameof(LegacyText));
        Patch(harmony, typeof(LocTable), nameof(LocTable.GetLocString), prefix: nameof(LegacyLocString));
        Patch(harmony, typeof(LocTable), nameof(LocTable.HasEntry), prefix: nameof(LegacyEntry));
    }

    public static string? GetLegacyText(string table, string key, string locale)
    {
        if (table == "cards" && DiyCardText.Get(key, locale) is { } diyCardText) return diyCardText;
        if (table == "powers" && DiyPowerText.Get(key, locale) is { } diyPowerText) return diyPowerText;
        var entries = table == "cards" ? CardText : table == "powers" ? PowerText : null;
        if (entries == null || !entries.TryGetValue(key, out var text)) return null;
        return locale == "zhs" ? text.Chinese : text.English;
    }

    private static bool LegacyText(string key, string ____name, ref string __result)
    {
        var text = GetLegacyText(____name, key, LocManager.Instance?.Language ?? "eng");
        if (text == null) return true;
        __result = text;
        return false;
    }

    private static bool LegacyLocString(string key, string ____name, ref LocString __result)
    {
        if (GetLegacyText(____name, key, "eng") == null) return true;
        __result = new LocString(____name, key);
        return false;
    }

    private static bool LegacyEntry(string key, string ____name, ref bool __result)
    {
        if (GetLegacyText(____name, key, "eng") == null) return true;
        __result = true;
        return false;
    }
}
