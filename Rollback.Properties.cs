using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace FoolRollback;

public static partial class FoolRollbackMod
{
    private static readonly Dictionary<Type, int> Costs = new()
    {
        [typeof(ArrowStab)] = 1, [typeof(KiChant)] = 0, [typeof(Coda)] = 4,
        [typeof(Tune)] = 2, [typeof(Uproot)] = 1, [typeof(Lullaby)] = 0,
        [typeof(WahChoKi)] = 1, [typeof(ShowOff)] = 1
    };

    private static readonly Dictionary<Type, CardRarity> Rarities = new()
    {
        [typeof(TwinShot)] = CardRarity.Uncommon, [typeof(HeavyShot)] = CardRarity.Common,
        [typeof(Motif)] = CardRarity.Uncommon, [typeof(ExplosiveArrows)] = CardRarity.Rare,
        [typeof(Archery)] = CardRarity.Uncommon
    };

    private static void Patch(Harmony harmony, Type type, string method, string? prefix = null, string? postfix = null, Type[]? args = null)
    {
        var target = AccessTools.DeclaredMethod(type, method, args) ?? throw new MissingMethodException(type.FullName, method);
        harmony.Patch(target, prefix: prefix == null ? null : Handler(prefix), postfix: postfix == null ? null : Handler(postfix));
    }

    private static HarmonyMethod Handler(string name) => new(typeof(FoolRollbackMod), name);

    private static void PatchProperties(Harmony harmony)
    {
        Patch(harmony, typeof(CardModel), "get_CanonicalEnergyCost", postfix: nameof(OldCost));
        Patch(harmony, typeof(CardModel), "get_Rarity", postfix: nameof(OldRarity));
        Patch(harmony, typeof(CardModel), "get_Type", postfix: nameof(CustomType));
        Patch(harmony, typeof(CardModel), "get_GainsBlock", postfix: nameof(CustomGainsBlock));
        Patch(harmony, typeof(CardModel), "get_CanonicalKeywords", postfix: nameof(OldKeywords));
        Patch(harmony, typeof(MythicForm), "get_CanonicalKeywords", postfix: nameof(OldKeywords));
        foreach (var type in new[] { typeof(Tune), typeof(MelodicShot), typeof(Simpleton), typeof(ChoChorus), typeof(MythicForm), typeof(Quietus), typeof(AllIsWell) })
            Patch(harmony, type, "OnUpgrade", prefix: nameof(OldUpgrade));
        Patch(harmony, typeof(Lullaby), "OnUpgrade", postfix: nameof(AddInnate));
    }

    private static void OldCost(CardModel __instance, ref int __result)
    {
        if (Costs.TryGetValue(__instance.GetType(), out var cost)) __result = cost;
    }

    private static void OldRarity(CardModel __instance, ref CardRarity __result)
    {
        if (Rarities.TryGetValue(__instance.GetType(), out var rarity)) __result = rarity;
    }

    private static void CustomType(CardModel __instance, ref CardType __result)
    {
        if (__instance is AllIsWell) __result = CardType.Skill;
    }

    private static void CustomGainsBlock(CardModel __instance, ref bool __result)
    {
        if (__instance is AllIsWell) __result = true;
    }

    private static void OldKeywords(CardModel __instance, ref IEnumerable<CardKeyword> __result)
    {
        if (__instance is ChoChorus or AllIsWell) __result = new[] { CardKeyword.Exhaust };
        else if (__instance is HeavyShot) __result = new[] { CardKeyword.Retain };
        else if (__instance is MythicForm) __result = Array.Empty<CardKeyword>();
    }

    private static bool OldUpgrade(CardModel __instance)
    {
        switch (__instance)
        {
            case Quietus:
                __instance.AddKeyword(CardKeyword.Retain);
                break;
            case AllIsWell:
                __instance.RemoveKeyword(CardKeyword.Exhaust);
                break;
            case ChoChorus:
                __instance.EnergyCost.UpgradeBy(-1);
                return true;
            case Tune or Simpleton:
                __instance.EnergyCost.UpgradeBy(-1);
                break;
            case MelodicShot:
                __instance.EnergyCost.UpgradeBy(-1);
                __instance.DynamicVars.Damage.UpgradeValueBy(1);
                break;
        }
        return false;
    }

    private static void AddInnate(Lullaby __instance) => __instance.AddKeyword(CardKeyword.Innate);
}
