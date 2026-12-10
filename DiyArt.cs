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

    // Mockups use an interior crop. A standalone drawing is fitted in full.
    private const float PortraitAspect = 250f / 190f;
    private static readonly Rect2 AttackRegion = new(169, 165, 310, 236);
    private static readonly Rect2 SkillRegion = new(149, 169, 350, 266);
    private static readonly Rect2 PowerRegion = new(167, 169, 314, 239);
    private static readonly Rect2?[] Regions =
    {
        AttackRegion, AttackRegion, SkillRegion, SkillRegion, AttackRegion, PowerRegion,
        SkillRegion, SkillRegion, SkillRegion, SkillRegion, SkillRegion, SkillRegion, PowerRegion, null, AttackRegion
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

    private static Texture2D? ReadPortrait(int artNumber, Rect2? crop)
    {
        using var stream = typeof(DiyArt).Assembly.GetManifestResourceStream(ResourceName(artNumber));
        if (stream is null)
            return null;

        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        using var image = new Image();
        if (image.LoadJpgFromBuffer(bytes.ToArray()) != Error.Ok)
            return null;

        var size = new Vector2(image.GetWidth(), image.GetHeight());
        var padding = crop.HasValue ? Vector2.Zero :
            new Vector2(Math.Max(size.X, size.Y * PortraitAspect), Math.Max(size.Y, size.X / PortraitAspect)) - size;
        return new AtlasTexture
        {
            Atlas = ImageTexture.CreateFromImage(image),
            Region = crop ?? new Rect2(Vector2.Zero, size),
            Margin = new Rect2(padding / 2, padding),
            FilterClip = true
        };
    }
}
