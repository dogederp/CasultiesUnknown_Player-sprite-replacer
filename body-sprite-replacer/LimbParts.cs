using System;
using System.Collections.Generic;

// The game names each limb object after its part and its copy: FootF, FootB,
// UpArmF, UpArmB, ThighF, ThighB, and so on. The letter is the limb copy, not
// the facing. F is the character's right limb. B is the left limb.
//
// Only five Body sprites are drawn on two limbs: the upper arm, the forearm,
// the thigh, the crus, and the foot. The hands already have one sprite each.
// A skin can give the two copies different art with _front and _back.
internal static class LimbParts
{
    private static readonly string[] SharedPrefixes =
    {
        "UpArm",
        "DownArm",
        "Thigh",
        "Crus",
        "Foot"
    };

    // The Body sprite names that the game draws on two limbs. The default
    // folder gets a copy template for each of these names.
    internal static readonly HashSet<string> SharedBodyNames = new HashSet<string>(StringComparer.Ordinal)
    {
        "experimentUpArm",
        "experimentDownArm",
        "experimentThigh",
        "experimentCrus",
        "experimentFoot",
        "milkyuparm",
        "mildownarm",
        "milkythigh",
        "milkycrus",
        "milkyfoot",
        "duneUpArm",
        "duneUpArmAlt",
        "duneDownArm",
        "duneDownArmAlt",
        "duneThigh",
        "duneThighAlt",
        "duneCrus",
        "duneFoot"
    };

    internal static LimbSide Of(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return LimbSide.None;

        bool shared = false;
        for (int i = 0; i < SharedPrefixes.Length; i++)
        {
            if (!objectName.StartsWith(SharedPrefixes[i], StringComparison.Ordinal)) continue;
            shared = true;
            break;
        }

        if (!shared) return LimbSide.None;
        if (objectName.EndsWith("F", StringComparison.Ordinal)) return LimbSide.Front;
        if (objectName.EndsWith("B", StringComparison.Ordinal)) return LimbSide.Back;
        return LimbSide.None;
    }

    internal static bool IsSharedPart(string spriteName)
    {
        return !string.IsNullOrEmpty(spriteName) && SharedBodyNames.Contains(spriteName);
    }
}
