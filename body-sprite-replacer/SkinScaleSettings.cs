using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Per-skin sprite scale settings, stored as "scale.txt" in a slot folder
// (next to Body/, Head/, and WoundView/). This class is deliberately free of
// Unity types so it can be unit-tested outside the game.
//
// File format (key=value, one per line, # or ; starts a comment):
//   scaleX=1.5     horizontal sprite scale multiplier (aliases: width, widthScale)
//   scaleY=0.8     vertical sprite scale multiplier (aliases: height, heightScale)
//   hitbox=true    also scale the body hitbox (Body.col) by the same factors
internal sealed class SkinScaleSettings
{
    internal const string FileName = "scale.txt";
    internal const float MinScale = 0.05f;
    internal const float MaxScale = 20f;
    private const int MaxDimension = 8192;

    internal float ScaleX = 1f;
    internal float ScaleY = 1f;
    internal bool Hitbox;

    internal static readonly SkinScaleSettings Default = new SkinScaleSettings();

    // True when the sprite size changes. The hitbox flag alone does nothing
    // visible, so it does not count as a sprite scale.
    internal bool HasSpriteScale => ScaleX != 1f || ScaleY != 1f;

    internal bool IsDefault => !HasSpriteScale && !Hitbox;

    internal static SkinScaleSettings Parse(string text, List<string> warnings)
    {
        var settings = new SkinScaleSettings();
        if (string.IsNullOrEmpty(text)) return settings;

        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0) continue;
            if (line.StartsWith("#", StringComparison.Ordinal) ||
                line.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            int split = line.IndexOf('=');
            if (split < 0) split = line.IndexOf(':');
            if (split <= 0)
            {
                Warn(warnings, "scale.txt line " + (i + 1) + " ignored (expected key=value): " + line);
                continue;
            }

            string key = line.Substring(0, split).Trim().ToLowerInvariant();
            string raw = line.Substring(split + 1).Trim();
            // Values are numbers or booleans, so # and ; always start a comment.
            int comment = raw.IndexOf('#');
            if (comment < 0) comment = raw.IndexOf(';');
            if (comment >= 0) raw = raw.Substring(0, comment).Trim();

            switch (key)
            {
                case "scalex":
                case "width":
                case "widthscale":
                    if (!TryParseFloat(raw, out float x))
                    {
                        Warn(warnings, "scale.txt line " + (i + 1) + ": cannot read scaleX value '" + raw + "'");
                        break;
                    }
                    settings.ScaleX = ClampScale(x);
                    break;
                case "scaley":
                case "height":
                case "heightscale":
                    if (!TryParseFloat(raw, out float y))
                    {
                        Warn(warnings, "scale.txt line " + (i + 1) + ": cannot read scaleY value '" + raw + "'");
                        break;
                    }
                    settings.ScaleY = ClampScale(y);
                    break;
                case "hitbox":
                case "applyhitbox":
                    if (!TryParseBool(raw, out bool hitbox))
                    {
                        Warn(warnings, "scale.txt line " + (i + 1) + ": cannot read hitbox value '" + raw + "'");
                        break;
                    }
                    settings.Hitbox = hitbox;
                    break;
                default:
                    Warn(warnings, "scale.txt line " + (i + 1) + ": unknown key '" + key + "'");
                    break;
            }
        }

        return settings;
    }

    internal string Serialize()
    {
        var builder = new StringBuilder();
        builder.Append("# Skin scale for this slot. scaleX/scaleY resize the sprites,");
        builder.Append("\n# hitbox=true also resizes the body hitbox by the same factors.");
        builder.Append("\nscaleX=").Append(FormatScale(ScaleX));
        builder.Append("\nscaleY=").Append(FormatScale(ScaleY));
        builder.Append("\nhitbox=").Append(Hitbox ? "true" : "false");
        builder.Append('\n');
        return builder.ToString();
    }

    internal static SkinScaleSettings LoadFromFile(string path, List<string> warnings)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return new SkinScaleSettings();
            return Parse(File.ReadAllText(path), warnings);
        }
        catch (Exception ex)
        {
            Warn(warnings, "Could not read " + path + ": " + ex.Message);
            return new SkinScaleSettings();
        }
    }

    internal static bool SaveToFile(string path, SkinScaleSettings settings)
    {
        if (string.IsNullOrEmpty(path) || settings == null) return false;
        try
        {
            File.WriteAllText(path, settings.Serialize());
            return true;
        }
        catch
        {
            return false;
        }
    }

    internal static bool TryDeleteFile(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                File.Delete(path);
                return true;
            }
        }
        catch
        {
        }
        return false;
    }

    // Pixel dimension after scaling. Always at least 1, capped so a huge
    // factor cannot allocate an absurd texture.
    internal static int ScaledDimension(int pixels, float scale)
    {
        if (pixels < 1) pixels = 1;
        if (float.IsNaN(scale) || scale <= 0f) return pixels;
        double scaled = Math.Round(pixels * (double)scale);
        if (scaled < 1d) return 1;
        if (scaled > MaxDimension) return MaxDimension;
        return (int)scaled;
    }

    internal static float ClampScale(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return 1f;
        if (value < MinScale) return MinScale;
        if (value > MaxScale) return MaxScale;
        return value;
    }

    internal static bool TryParseFloat(string raw, out float value)
    {
        value = 0f;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        // Accept both "1.5" and "1,5".
        string normalized = raw.Trim().Replace(',', '.');
        if (!float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return false;
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    internal static bool TryParseBool(string raw, out bool value)
    {
        value = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        switch (raw.Trim().ToLowerInvariant())
        {
            case "true":
            case "yes":
            case "on":
            case "1":
                value = true;
                return true;
            case "false":
            case "no":
            case "off":
            case "0":
                value = false;
                return true;
            default:
                return false;
        }
    }

    private static string FormatScale(float value)
    {
        return value.ToString("0.####", CultureInfo.InvariantCulture);
    }

    private static void Warn(List<string> warnings, string message)
    {
        if (warnings != null) warnings.Add(message);
    }
}
