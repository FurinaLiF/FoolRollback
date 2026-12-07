using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;

namespace FoolRollback;

[ModInitializer(nameof(Initialize))]
public static partial class FoolRollbackMod {
    // name -> (dynamic variable, old base, extra adjustment after current upgrade)
    private static readonly Dictionary<string, (string key, decimal value, decimal upgrade)[]> Rules = new() {
        ["TwinShot"] = new[] { ("Damage",3m,-3m), ("HitCount",3m,1m) },
        ["BlossomShot"] = new[] { ("Damage",9m,-1m) },
        ["WahKi"] = new[] { ("Damage",2m,1m) },
        ["HeavyShot"] = new[] { ("Damage",16m,3m) },
        ["Quietus"] = new[] { ("QuietusPower",3m,0m) },
        ["Archery"] = new[] { ("AimPower",4m,-1m) },
        ["Lullaby"] = new[] { ("LullabyPower",20m,-4m) },
        ["WahChoKi"] = new[] { ("Damage",9m,1m), ("Block",9m,1m) },
        ["ChoReady"] = new[] { ("Block",8m,1m), ("AimPower",3m,1m) },
        ["WahHammer"] = new[] { ("Damage",9m,1m) },
        ["RepeatShot"] = new[] { ("Damage",13m,2m) },
        ["ViolentChord"] = new[] { ("ViolentChordPower",9m,1m) },
        ["SongPath"] = new[] { ("SongPathPower",5m,0m) },
        ["Vitriol"] = new[] { ("Cards",1m,0m) },
        ["ChoFirm"] = new[] { ("Block",6m,0m) },
        ["ChoBarbs"] = new[] { ("Block",7m,0m), ("ChoBarbsPower",3m,0m) },
        ["Bounce"] = new[] { ("StretchPower",10m,0m) },
        ["SelfDeprecate"] = new[] { ("Joy",2m,0m) },
        ["KiRest"] = new[] { ("Energy",5m,0m) },
        ["Jest"] = new[] { ("Block",14m,0m) },
        ["ChoChorus"] = new[] { ("Block",12m,-1m) },
        ["TheEmperor"] = new[] { ("Energy",7m,1m) },
        ["TheTower"] = new[] { ("ExtraDamage",2m,0m) },
        ["Temperance"] = new[] { ("Block",30m,0m) },
        ["TheHermit"] = new[] { ("Cards",2m,0m) },
        ["Death"] = new[] { ("DoomPower",75m,9m) },
        ["ExplosiveArrows"] = new[] { ("ExplosiveArrowsPower",6m,-1m) }
    };
    public static void Initialize() {
        var harmony = new Harmony("local.fool.rollback");
        PatchProperties(harmony);
        PatchCombat(harmony);
        PatchLocalization(harmony);
        DiyOptions.Patch(harmony);
        DiyArt.Patch(harmony);
        DiyMechanics.Patch(harmony);
        DiyVibratingStringPower.Patch(harmony);
        var assembly = typeof(CardModel).Assembly;
        foreach (var entry in Rules) {
            var type = assembly.GetType("MegaCrit.Sts2.Core.Models.Cards." + entry.Key, true)!;
            var getter = AccessTools.DeclaredPropertyGetter(type, "CanonicalVars") ?? throw new MissingMethodException(entry.Key, "get_CanonicalVars");
            harmony.Patch(getter, postfix: new HarmonyMethod(typeof(FoolRollbackMod), nameof(PatchVars)));
            if (entry.Value.Any(x => x.upgrade != 0m)) {
                var upgrade = AccessTools.DeclaredMethod(type, "OnUpgrade") ?? throw new MissingMethodException(entry.Key, "OnUpgrade");
                harmony.Patch(upgrade, postfix: new HarmonyMethod(typeof(FoolRollbackMod), nameof(PatchUpgrade)));
            }
        }
    }
    public static void PatchVars(MethodBase __originalMethod, ref IEnumerable<DynamicVar> __result) {
        var rules = Rules[__originalMethod.DeclaringType!.Name];
        var vars = __result.ToArray();
        foreach (var rule in rules) {
            var variable = vars.Single(v => v.Name == rule.key);
            variable.BaseValue = rule.value;
        }
        __result = vars;
    }
    public static void PatchUpgrade(CardModel __instance) {
        foreach (var rule in Rules[__instance.GetType().Name])
            if (rule.upgrade != 0m) __instance.DynamicVars[rule.key].UpgradeValueBy(rule.upgrade);
    }
}
