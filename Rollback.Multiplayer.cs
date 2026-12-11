using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace FoolRollback;

public static partial class FoolRollbackMod
{
    private const string DiyEnabledMarker = "FoolRollback:DIY:on";
    private const string DiyDisabledMarker = "FoolRollback:DIY:off";
    private const string DiyMismatchBody = "FOOL_ROLLBACK_DIY_MISMATCH.body";

    private static void PatchMultiplayer(Harmony harmony)
    {
        Patch(harmony, typeof(PeerVersionInfo), nameof(PeerVersionInfo.LocalDefault), postfix: nameof(AdvertiseDiySetting));
        Patch(harmony, typeof(NErrorPopup), nameof(NErrorPopup.LocStringFromNetError), prefix: nameof(ShowDiyMismatch));
    }

    // The native handshake rejects unequal gameplay lists. Keep the real mod ID and version in the list.
    private static void AdvertiseDiySetting(ref PeerVersionInfo __result)
    {
        (__result.gameplayAffectingMods ??= new List<string>()).Add(
            DiyOptions.EnabledAtStartup ? DiyEnabledMarker : DiyDisabledMarker);
    }

    private static bool ShowDiyMismatch(ref NetErrorInfo info, ref bool showReportBugButton, ref LocString __result)
    {
        if (info.GetReason() != NetError.ModMismatch || info.ConnectionExtraInfo is not { } connection)
            return true;

        bool? localSetting = ReadDiyMarker(connection.localInfo);
        bool? remoteSetting = ReadDiyMarker(connection.remoteInfo);
        PeerVersionInfo local = WithoutDiyMarker(connection.localInfo);
        PeerVersionInfo remote = WithoutDiyMarker(connection.remoteInfo);
        info.ConnectionExtraInfo = connection with { localInfo = local, remoteInfo = remote };

        string? localVersion = local.gameplayAffectingMods?.FirstOrDefault(
            mod => mod.StartsWith("FoolRollback-", StringComparison.Ordinal));
        if (!localSetting.HasValue || !remoteSetting.HasValue || localSetting == remoteSetting ||
            localVersion == null || remote.gameplayAffectingMods?.Contains(localVersion) != true)
            return true;

        string otherModDifferences = info.GetErrorString();
        __result = new LocString("main_menu_ui", DiyMismatchBody);
        __result.Add("otherMods", string.IsNullOrWhiteSpace(otherModDifferences) ? "" : "\n\n" + otherModDifferences.TrimEnd());
        showReportBugButton = false;
        return false;
    }

    private static bool? ReadDiyMarker(PeerVersionInfo peer)
    {
        if (peer.gameplayAffectingMods is not { } mods || mods.Count(IsDiyMarker) != 1)
            return null;
        return mods.Contains(DiyEnabledMarker);
    }

    private static PeerVersionInfo WithoutDiyMarker(PeerVersionInfo peer)
    {
        peer.gameplayAffectingMods = peer.gameplayAffectingMods?.Where(mod => !IsDiyMarker(mod)).ToList();
        return peer;
    }

    private static bool IsDiyMarker(string mod) => mod is DiyEnabledMarker or DiyDisabledMarker;
}
