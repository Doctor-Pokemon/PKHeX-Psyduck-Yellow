using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;

namespace PKHeX.Drawing.PokeSprite;

/// <summary>
/// Bag pictures for Psyduck Yellow saves, in order: the project's own drawings, PKHeX's item library,
/// then the game's pictures, only if a local psyduck_items_game.zip made from your own ROM is present (not distributed).
/// </summary>
public static class PsyduckYellowItemSprites
{
    private static readonly Dictionary<int, Bitmap?> Cache = [];

    public static Bitmap? Get(int item)
    {
        if (!Cache.TryGetValue(item, out var picture))
            Cache[item] = picture = FromZip("psyduck_items.zip", item) ?? FromLibrary(item) ?? FromZip("psyduck_items_game.zip", item);
        return picture;
    }

    private static Bitmap? FromLibrary(int item)
    {
        var id = item switch
        {
            486 => 487, 487 => 486, // the game's Yellow and Blue Apricorn are the other way round
            1077 => 442, // Map Reader wears the Town Map
            1078 => 444, // Stone Case wears the Coin Case
            1079 => 433, // Trainer Journal wears the Guidebook
            1082 or 1083 => 111, // Odd Keystone
            1128 => 0, // Field Kit: the library has another item under this number
            _ => item,
        };
        if (id == 0)
            return null;
        if (SpriteUtil.GetItemSprite(id) is { } small)
            return small;
        return SpriteUtil.GetItemSpriteA(id) is { } art ? Fit(art, 24) : null;
    }

    private static Bitmap Fit(Bitmap source, int size)
    {
        var scale = Math.Min(1f, (float)size / Math.Max(source.Width, source.Height));
        var result = new Bitmap(Math.Max(1, (int)(source.Width * scale)), Math.Max(1, (int)(source.Height * scale)));
        using var graphics = Graphics.FromImage(result);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(source, 0, 0, result.Width, result.Height);
        return result;
    }

    private static Bitmap? FromZip(string name, int item)
    {
        using var stream = typeof(PsyduckYellowItemSprites).Assembly.GetManifestResourceStream(name);
        if (stream is null)
            return null;
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.GetEntry($"{item}.png") is not { } entry)
            return null;
        using var data = new MemoryStream();
        using (var source = entry.Open())
            source.CopyTo(data);
        using var decoded = new Bitmap(data);
        return new Bitmap(decoded);
    }
}
