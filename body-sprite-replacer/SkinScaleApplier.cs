using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Applies a slot's SkinScaleSettings: resamples sprite textures to the
// configured width/height scale, and optionally resizes the body hitbox.
//
// The game's Body.HandlePhysics rewrites Body.col.size every physics frame
// from the private Body.origColSize (a crouch lerp). Writing origColSize
// through reflection makes the scaled size stick, and the crouch shrink
// stays proportional. The original size is kept per body in a
// BodyHitboxScale component so switching back to default restores it.
internal static class SkinScaleApplier
{
    private static FieldInfo _origColSizeField;
    private static bool _origColSizeMissing;

    // Bilinear CPU resample. Returns the source texture when the scale is a
    // no-op, otherwise a new texture the caller owns.
    internal static Texture2D ScaleTexture(Texture2D source, float scaleX, float scaleY)
    {
        if (source == null) return null;

        int width = SkinScaleSettings.ScaledDimension(source.width, scaleX);
        int height = SkinScaleSettings.ScaledDimension(source.height, scaleY);
        if (width == source.width && height == source.height) return source;

        var result = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = source.filterMode
        };

        Color32[] src = source.GetPixels32();
        var dst = new Color32[width * height];
        float fx = (float)source.width / width;
        float fy = (float)source.height / height;

        for (int y = 0; y < height; y++)
        {
            float sampleY = (y + 0.5f) * fy - 0.5f;
            int y0 = (int)Math.Floor(sampleY);
            float wy = sampleY - y0;
            int y1 = y0 + 1;
            if (y0 < 0) { y0 = 0; wy = 0f; }
            if (y1 > source.height - 1) y1 = source.height - 1;
            if (y0 > source.height - 1) y0 = source.height - 1;

            for (int x = 0; x < width; x++)
            {
                float sampleX = (x + 0.5f) * fx - 0.5f;
                int x0 = (int)Math.Floor(sampleX);
                float wx = sampleX - x0;
                int x1 = x0 + 1;
                if (x0 < 0) { x0 = 0; wx = 0f; }
                if (x1 > source.width - 1) x1 = source.width - 1;
                if (x0 > source.width - 1) x0 = source.width - 1;

                dst[y * width + x] = SampleBilinear(src, source.width,
                    x0, y0, x1, y1, wx, wy);
            }
        }

        result.SetPixels32(dst);
        result.Apply();
        return result;
    }

    private static Color32 SampleBilinear(Color32[] pixels, int width,
        int x0, int y0, int x1, int y1, float wx, float wy)
    {
        Color32 c00 = pixels[y0 * width + x0];
        Color32 c10 = pixels[y0 * width + x1];
        Color32 c01 = pixels[y1 * width + x0];
        Color32 c11 = pixels[y1 * width + x1];

        float top = 1f - wy;
        float bottom = wy;
        float left = 1f - wx;
        float right = wx;

        int r = RoundChannel(c00.r * left * top + c10.r * right * top + c01.r * left * bottom + c11.r * right * bottom);
        int g = RoundChannel(c00.g * left * top + c10.g * right * top + c01.g * left * bottom + c11.g * right * bottom);
        int b = RoundChannel(c00.b * left * top + c10.b * right * top + c01.b * left * bottom + c11.b * right * bottom);
        int a = RoundChannel(c00.a * left * top + c10.a * right * top + c01.a * left * bottom + c11.a * right * bottom);
        return new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    }

    private static int RoundChannel(float value)
    {
        int rounded = (int)Math.Round(value);
        if (rounded < 0) return 0;
        if (rounded > 255) return 255;
        return rounded;
    }

    // Applies the hitbox part of a skin's scale to one body. A null or
    // hitbox-less setting restores the original collider size.
    internal static void ApplyToBody(Body body, SkinScaleSettings scale)
    {
        if (body == null) return;

        BodyHitboxScale tracker = body.GetComponent<BodyHitboxScale>();
        if (tracker == null)
            tracker = body.gameObject.AddComponent<BodyHitboxScale>();

        tracker.Capture(body);

        if (scale == null || !scale.Hitbox || !tracker.HasOriginal)
        {
            RestoreBody(body, tracker);
            return;
        }

        Vector2 target = new Vector2(
            tracker.OriginalColSize.x * scale.ScaleX,
            tracker.OriginalColSize.y * scale.ScaleY);

        if (!SetOrigColSize(body, target))
        {
            RestoreBody(body, tracker);
            return;
        }

        if (body.col != null && body.col.size != target)
            body.col.size = target;
    }

    internal static void RestoreBody(Body body, BodyHitboxScale tracker = null)
    {
        if (body == null) return;
        if (tracker == null) tracker = body.GetComponent<BodyHitboxScale>();
        if (tracker == null || !tracker.HasOriginal) return;

        SetOrigColSize(body, tracker.OriginalColSize);
        if (body.col != null && body.col.size != tracker.OriginalColSize)
            body.col.size = tracker.OriginalColSize;
    }

    private static FieldInfo OrigColSizeField()
    {
        if (_origColSizeField == null && !_origColSizeMissing)
        {
            _origColSizeField = AccessTools.Field(typeof(Body), "origColSize");
            if (_origColSizeField == null)
            {
                _origColSizeMissing = true;
                if (SpriteReplacerPlugin.Log != null)
                    SpriteReplacerPlugin.Log.LogWarning(
                        "Body.origColSize not found. Hitbox scaling is disabled.");
            }
        }
        return _origColSizeField;
    }

    internal static Vector2? ReadOrigColSize(Body body)
    {
        FieldInfo field = OrigColSizeField();
        if (field == null || body == null) return null;
        try
        {
            return (Vector2)field.GetValue(body);
        }
        catch
        {
            return null;
        }
    }

    private static bool SetOrigColSize(Body body, Vector2 value)
    {
        FieldInfo field = OrigColSizeField();
        if (field == null || body == null) return false;
        try
        {
            field.SetValue(body, value);
            return true;
        }
        catch (Exception ex)
        {
            if (SpriteReplacerPlugin.Log != null)
                SpriteReplacerPlugin.Log.LogWarning("Could not set Body.origColSize: " + ex.Message);
            return false;
        }
    }
}

// Remembers the body's original hitbox base size so the mod can restore it
// when the active skin has no hitbox scaling.
public sealed class BodyHitboxScale : MonoBehaviour
{
    internal Vector2 OriginalColSize;
    internal bool HasOriginal;

    internal void Capture(Body body)
    {
        if (HasOriginal || body == null) return;
        Vector2? original = SkinScaleApplier.ReadOrigColSize(body);
        if (original.HasValue)
        {
            OriginalColSize = original.Value;
            HasOriginal = true;
        }
    }
}
