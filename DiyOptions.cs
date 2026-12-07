using System;
using System.IO;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace FoolRollback;

public static class DiyOptions
{
    private const string SwitchName = "FoolRollbackDiySwitch";
    private static readonly string SettingsPath = Path.Combine(
        System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData),
        "SlayTheSpire2", "mod_configs", "FoolRollback.diy");

    private static readonly Type[] RewardTypes =
    {
        typeof(DiyDrawbow), typeof(DiyTaunt), typeof(DiyHeartwall), typeof(DiyDiviningStrike),
        typeof(DiyRiver), typeof(DiyWahChoKi), typeof(DiyChant), typeof(DiyBorrowedArrow),
        typeof(DiyPrelude), typeof(DiyBittersweet), typeof(DiyForesee), typeof(DiyVibratingString)
    };

    public static bool EnabledAtStartup { get; private set; }
    public static Type[] CardTypes => RewardTypes.Append(typeof(DiyStrayShot)).ToArray();

    public static ReadOnlySpan<Type> RewardCardTypes(bool enabled) =>
        enabled ? RewardTypes : ReadOnlySpan<Type>.Empty;

    internal static void Patch(Harmony harmony)
    {
        EnabledAtStartup = ReadSetting();
        foreach (var type in RewardCardTypes(EnabledAtStartup))
            ModHelper.AddModelToPool(typeof(FoolCardPool), type);
        harmony.Patch(AccessTools.DeclaredMethod(typeof(NSettingsScreen), "_Ready"),
            postfix: new HarmonyMethod(typeof(DiyOptions), nameof(AddSwitch)));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(NSettingsPanel), "IsSettingsOption"),
            postfix: new HarmonyMethod(typeof(DiyOptions), nameof(IncludeSwitchInNavigation)));
    }

    private static bool ReadSetting()
    {
        try { return File.ReadAllText(SettingsPath).Trim() == "1"; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static void AddSwitch(NSettingsScreen __instance)
    {
        var panel = __instance.GetNodeOrNull<NSettingsPanel>("%GeneralSettings");
        if (panel?.Content is not { } content || content.GetNodeOrNull<CheckButton>(SwitchName) != null) return;

        bool chinese = LocManager.Instance?.Language == "zhs";
        bool saved = ReadSetting();
        string title = chinese ? "是否启用部分 DIY 卡牌" : "Enable optional DIY cards";
        string restart = chinese ? "（重启游戏后生效）" : " (takes effect after restart)";
        var toggle = new CheckButton
        {
            Name = SwitchName,
            Text = title + (saved == EnabledAtStartup ? "" : restart),
            TooltipText = chinese ? "启用后，这批 DIY 卡会加入愚者牌池。重启游戏后生效。" :
                "Adds the optional DIY cards to the Fool card pool after restarting the game.",
            ButtonPressed = saved,
            CustomMinimumSize = new Vector2(0, 50)
        };
        toggle.AddThemeFontSizeOverride("font_size", 28);
        if (chinese && FontManager.GetSubstituteFont("zhs", FontType.Regular) is { } font)
            toggle.AddThemeFontOverride("font", font);
        toggle.Toggled += value =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                string pending = SettingsPath + ".tmp";
                File.WriteAllText(pending, value ? "1" : "0");
                File.Move(pending, SettingsPath, overwrite: true);
                saved = value;
                toggle.Text = title + (value == EnabledAtStartup ? "" : restart);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                toggle.SetPressedNoSignal(saved);
                toggle.Text = title + (chinese ? "（保存失败）" : " (could not save)");
                GD.PushError($"FoolRollback DIY setting: {error.Message}");
            }
        };
        content.AddChild(toggle);
        content.MoveChild(toggle, Math.Min(1, content.GetChildCount() - 1));
        var refreshSize = AccessTools.DeclaredMethod(typeof(NSettingsPanel), "RefreshSize");
        var updateNavigation = AccessTools.DeclaredMethod(typeof(NSettingsPanel), "UpdateNavigation");
        refreshSize.Invoke(panel, null);
        updateNavigation.Invoke(panel, null);
    }

    private static void IncludeSwitchInNavigation(Control c, ref bool __result)
    {
        if (c is CheckButton && c.Name == SwitchName) __result = true;
    }
}
