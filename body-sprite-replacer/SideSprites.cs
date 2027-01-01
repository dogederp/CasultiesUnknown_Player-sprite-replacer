using System;

// Sprite file suffixes. _left and _right name the facing direction. _front
// and _back name one copy of a limb that the game draws twice. A file without
// a suffix stays shared.
internal enum LimbSide
{
    None,
    Front,
    Back
}

internal static class SideSprites
{
    internal const string LeftSuffix = "_left";
    internal const string RightSuffix = "_right";
    internal const string FrontSuffix = "_front";
    internal const string BackSuffix = "_back";

    // Order in a file name is facing, then limb copy: name_left_front.
    internal static bool TryParse(string name, out string baseName, out bool hasFacing,
        out bool isRight, out LimbSide limbSide)
    {
        baseName = name;
        hasFacing = false;
        isRight = false;
        limbSide = LimbSide.None;
        if (string.IsNullOrEmpty(name)) return false;

        string work = name;

        if (work.EndsWith(BackSuffix, StringComparison.OrdinalIgnoreCase))
        {
            limbSide = LimbSide.Back;
            work = work.Substring(0, work.Length - BackSuffix.Length);
        }
        else if (work.EndsWith(FrontSuffix, StringComparison.OrdinalIgnoreCase))
        {
            limbSide = LimbSide.Front;
            work = work.Substring(0, work.Length - FrontSuffix.Length);
        }

        if (work.EndsWith(RightSuffix, StringComparison.OrdinalIgnoreCase))
        {
            hasFacing = true;
            isRight = true;
            work = work.Substring(0, work.Length - RightSuffix.Length);
        }
        else if (work.EndsWith(LeftSuffix, StringComparison.OrdinalIgnoreCase))
        {
            hasFacing = true;
            work = work.Substring(0, work.Length - LeftSuffix.Length);
        }

        if (work.Length == 0) return false;
        if (!hasFacing && limbSide == LimbSide.None) return false;

        baseName = work;
        return true;
    }

    internal static string BaseName(string name)
    {
        return TryParse(name, out string baseName, out _, out _, out _) ? baseName : name;
    }

    internal static string Key(string baseName, bool hasFacing, bool isRight, LimbSide limbSide)
    {
        string key = baseName;
        if (hasFacing) key += isRight ? RightSuffix : LeftSuffix;
        if (limbSide == LimbSide.Front) key += FrontSuffix;
        else if (limbSide == LimbSide.Back) key += BackSuffix;
        return key;
    }
}
