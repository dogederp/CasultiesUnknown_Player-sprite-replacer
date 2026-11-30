using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Writes the game's own body, head, and wound-view sprites to
// CustomSprites/<species>/default. The sprites are captured before the mod
// replaces them, so the folder always holds the game art.
internal static class DefaultSpriteExport
{
    private const string FolderName = "default";

    private static readonly Dictionary<string, Sprite> Captured =
        new Dictionary<string, Sprite>(StringComparer.Ordinal);

    internal static void Capture(Sprite sprite)
    {
        if (sprite == null) return;

        string name = sprite.name;
        if (string.IsNullOrEmpty(name) || Captured.ContainsKey(name)) return;
        if (FolderFor(name) == null) return;

        Captured[name] = sprite;
    }

    private static string FolderFor(string name)
    {
        if (SkinImporter.BodyNames.Contains(name)) return "Body";
        if (SkinImporter.HeadNames.Contains(name)) return "Head";
        if (SkinImporter.WoundViewNames.Contains(name)) return "WoundView";
        return null;
    }

    // Species folder for a stock sprite name. Shared wound art stays in Exp.
    private static int SpeciesFolder(string name)
    {
        if (name == "milkheadouter" || name == "milkheadmiddle") return 1;
        if (name == "headOuterDune" || name == "headMiddleDune") return 2;
        return 0;
    }

    // Writes only the files that are not on disk yet. A user can delete one
    // file to get a fresh copy, and an edited file is never overwritten.
    // A Body or Head sprite also gets a _right and a _left template, so each
    // side can be edited from the stock art.
    internal static int ExportNew()
    {
        if (Captured.Count == 0) return 0;

        int written = 0;

        foreach (KeyValuePair<string, Sprite> pair in Captured)
        {
            string folder = FolderFor(pair.Key);
            if (folder == null) continue;

            string root = Path.Combine(SpriteReplacerPlugin.SpeciesRoot(SpeciesFolder(pair.Key)), FolderName);
            string dir = Path.Combine(root, folder);

            written += Write(dir, pair.Key + ".png", pair.Value, false);

            // The wound view has no facing direction.
            if (folder == "Body" || folder == "Head")
            {
                // The stock art faces right. The game mirrors it to face left,
                // so the left template is the mirrored stock art.
                written += Write(dir, pair.Key + SideSprites.RightSuffix + ".png", pair.Value, false);
                written += Write(dir, pair.Key + SideSprites.LeftSuffix + ".png", pair.Value, true);
            }

            // Five body sprites are drawn on two limbs. Give each copy its own
            // template, so a skin can colour the left and right limb apart.
            if (folder == "Body" && LimbParts.IsSharedPart(pair.Key))
            {
                written += Write(dir, pair.Key + SideSprites.LeftSuffix + SideSprites.FrontSuffix + ".png",
                    pair.Value, true);
                written += Write(dir, pair.Key + SideSprites.LeftSuffix + SideSprites.BackSuffix + ".png",
                    pair.Value, true);
                written += Write(dir, pair.Key + SideSprites.RightSuffix + SideSprites.FrontSuffix + ".png",
                    pair.Value, false);
                written += Write(dir, pair.Key + SideSprites.RightSuffix + SideSprites.BackSuffix + ".png",
                    pair.Value, false);
            }
        }

        if (written > 0)
            SpriteReplacerPlugin.Log.LogInfo("Exported " + written + " default sprites.");

        return written;
    }

    private static int Write(string dir, string fileName, Sprite sprite, bool mirror)
    {
        string path = Path.Combine(dir, fileName);
        if (File.Exists(path)) return 0;

        byte[] png = Encode(sprite, mirror);
        if (png == null) return 0;

        try
        {
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, png);
            return 1;
        }
        catch (Exception ex)
        {
            SpriteReplacerPlugin.Log.LogWarning(
                "Could not export default sprite " + path + ": " + ex.Message);
            return 0;
        }
    }

    private static byte[] Encode(Sprite sprite, bool mirror)
    {
        Texture2D source = null;

        RenderTexture rt = null;
        RenderTexture previous = RenderTexture.active;
        Texture2D full = null;
        Texture2D cropped = null;
        Texture2D flipped = null;

        try
        {
            source = sprite.texture;
            if (source == null) return null;

            // Read through a render texture, so compressed and non-readable
            // game textures export the same way.
            rt = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;

            full = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            full.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
            full.Apply();
            RenderTexture.active = previous;

            Rect rect = sprite.packed ? sprite.textureRect : sprite.rect;
            int x = Mathf.RoundToInt(rect.x);
            int y = Mathf.RoundToInt(rect.y);
            int w = Mathf.RoundToInt(rect.width);
            int h = Mathf.RoundToInt(rect.height);

            if (w <= 0 || h <= 0 || x < 0 || y < 0 ||
                x + w > source.width || y + h > source.height)
            {
                x = 0;
                y = 0;
                w = source.width;
                h = source.height;
            }

            Texture2D image = full;
            if (w != source.width || h != source.height)
            {
                cropped = new Texture2D(w, h, TextureFormat.RGBA32, false);
                cropped.SetPixels(full.GetPixels(x, y, w, h));
                cropped.Apply();
                image = cropped;
            }

            if (mirror)
            {
                flipped = Mirror(image);
                if (flipped != null) image = flipped;
            }

            return ImageConversion.EncodeToPNG(image);
        }
        catch (Exception ex)
        {
            SpriteReplacerPlugin.Log.LogWarning(
                "Could not read sprite '" + sprite.name + "': " + ex.Message);
            return null;
        }
        finally
        {
            RenderTexture.active = previous;
            if (rt != null) RenderTexture.ReleaseTemporary(rt);
            if (flipped != null) UnityEngine.Object.Destroy(flipped);
            if (cropped != null) UnityEngine.Object.Destroy(cropped);
            if (full != null) UnityEngine.Object.Destroy(full);
        }
    }

    // Horizontal mirror. The left template is the stock art as the game shows
    // it when the player faces left.
    private static Texture2D Mirror(Texture2D source)
    {
        int width = source.width;
        int height = source.height;
        if (width <= 0 || height <= 0) return null;

        Color32[] pixels = source.GetPixels32();
        var mirrored = new Color32[pixels.Length];

        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
                mirrored[row + width - 1 - x] = pixels[row + x];
        }

        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.SetPixels32(mirrored);
        result.Apply();
        return result;
    }
}
