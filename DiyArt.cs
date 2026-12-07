using System;
using System.Globalization;
using System.IO;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace FoolRollback;

public static class DiyArt
{
    private const string ResourcePrefix = "FoolRollback.DiyArt.";

    // The supplied JPEGs are card mockups. Display only an interior rectangle in
    // the game's 250 x 190 portrait area, inside the authors' title and frame.
    private static readonly Rect2 AttackRegion = new(169, 165, 310, 236);
    private static readonly Rect2 SkillRegion = new(149, 169, 350, 266);
    private static readonly Rect2 PowerRegion = new(167, 169, 314, 239);
    private static readonly Rect2[] Regions =
    {
        AttackRegion, AttackRegion, SkillRegion, SkillRegion, AttackRegion, PowerRegion,
        SkillRegion, SkillRegion, SkillRegion, SkillRegion, SkillRegion, SkillRegion, PowerRegion
    };
    private static readonly Texture2D?[] Portraits = new Texture2D?[Regions.Length];

    public static string ResourceName(int artNumber) =>
        ResourcePrefix + (2 * artNumber - 1).ToString("D2", CultureInfo.InvariantCulture) + ".jpg";

    public static void Patch(Harmony harmony)
    {
        var prefix = new HarmonyMethod(typeof(DiyArt), nameof(UseAuthorPortrait));
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.Portrait)), prefix);
        harmony.Patch(AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.BigPortrait)), prefix);
    }

    private static bool UseAuthorPortrait(CardModel __instance, ref Texture2D __result)
    {
        if (__instance is not DiyFoolCard card)
            return true;

        var index = card.ArtNumber - 1;
        if (index < 0 || index >= Regions.Length)
            return true;

        var portrait = Portraits[index] ??= ReadPortrait(card.ArtNumber, Regions[index]);
        if (portrait is null)
            return true;

        __result = portrait;
        return false;
    }

    private static Texture2D? ReadPortrait(int artNumber, Rect2 region)
    {
        using var stream = typeof(DiyArt).Assembly.GetManifestResourceStream(ResourceName(artNumber));
        if (stream is null)
            return null;

        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadJpgFromBuffer(bytes.ToArray()) != Error.Ok)
            return null;

        return new AtlasTexture
        {
            Atlas = ImageTexture.CreateFromImage(image),
            Region = region,
            FilterClip = true
        };
    }
}
