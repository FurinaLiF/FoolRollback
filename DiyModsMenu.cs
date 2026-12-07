using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;

namespace FoolRollback;

internal static class DiyModsMenu
{
    private const string ModId = "FoolRollback";
    private const string OptionId = "enable_diy";
    private const string ApiNamespace = "STS2RitsuLib.Settings.";
    private static bool registered;
    private static bool registrationFailed;

    internal static void RegisterBeforeMainMenu() => TryRegister();

    // Resolve the optional framework only after the game's loader has initialized the mods.
    internal static bool TryRegister()
    {
        if (registered || registrationFailed) return registered;
        var settings = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "STS2-RitsuLib.Settings");
        if (settings == null) return false;

        try
        {
            var registry = ApiType(settings, "ModSettingsRegistry");
            var pageBuilder = ApiType(settings, "ModSettingsPageBuilder");
            var configure = BuilderAction(pageBuilder, nameof(ConfigurePage));
            var register = registry.GetMethod("Register", new[] { typeof(string), configure.GetType(), typeof(string) })
                ?? throw new MissingMethodException(registry.FullName, "Register");
            register.Invoke(null, new object?[] { ModId, configure, null });
            registered = true;
        }
        catch (Exception error) when (error is MemberAccessException or ArgumentException or TypeLoadException or IOException or TargetInvocationException)
        {
            registrationFailed = true;
            Log.Warn($"[FoolRollback] Could not register the optional Mods settings page: {error.GetBaseException().Message}");
        }
        return registered;
    }

    private static void ConfigurePage(object page)
    {
        var builder = page.GetType();
        var settings = builder.Assembly;
        var title = LocalizedText(settings, "愚者平衡回退", "FoolRollback");
        builder.GetMethod("WithTitle")!.Invoke(page, new[] { title });
        builder.GetMethod("WithModDisplayName")!.Invoke(page, new[] { title });
        var configure = BuilderAction(ApiType(settings, "ModSettingsSectionBuilder"), nameof(ConfigureSection));
        builder.GetMethod("AddSection")!.Invoke(page, new object[] { "expansion", configure });
    }

    private static void ConfigureSection(object section)
    {
        var builder = section.GetType();
        var settings = builder.Assembly;
        builder.GetMethod("WithTitle")!.Invoke(section, new[] { LocalizedText(settings, "扩展内容", "Expansion content") });
        var bindings = ApiType(settings, "ModSettingsBindings");
        var callback = bindings.GetMethod("Callback")!.MakeGenericMethod(typeof(bool));
        var binding = callback.Invoke(null, new object[]
        {
            ModId, OptionId, (Func<bool>)DiyOptions.ReadSetting, (Action<bool>)DiyOptions.WriteSetting,
            (Action)(() => { }), Type.Missing
        });
        builder.GetMethod("AddToggle")!.Invoke(section, new[]
        {
            OptionId,
            LocalizedText(settings, DiyOptions.ChineseTitle, DiyOptions.EnglishTitle),
            binding,
            LocalizedText(settings, DiyOptions.ChineseHelp, DiyOptions.EnglishHelp),
            null
        });
    }

    private static Type ApiType(Assembly settings, string name) => settings.GetType(ApiNamespace + name, throwOnError: true)!;

    private static Delegate BuilderAction(Type builder, string method) =>
        typeof(DiyModsMenu).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate(typeof(Action<>).MakeGenericType(builder));

    private static object LocalizedText(Assembly settings, string chinese, string english)
    {
        Func<string> resolve = () => LocManager.Instance?.Language is "zhs" or "zht" ? chinese : english;
        return ApiType(settings, "ModSettingsText").GetMethod("Dynamic", new[] { typeof(Func<string>) })!
            .Invoke(null, new object[] { resolve })!;
    }
}
