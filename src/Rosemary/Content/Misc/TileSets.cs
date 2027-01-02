using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public static partial class MiscTileSets
{
    // Should be noted that this works above the encumbering stone and will disable pickups for hearts and mana.
    private static bool[] noPassiveFall = [];

    private static bool[] allowSlopedAnchor = [];

    private static TileGlowMode[] glowsWhenSteppedOn = [];
    private static Color?[] stepGlowColorOverride = [];

    private static Mod Mod => ModContent.GetInstance<ModImpl>();

    [ModSystemHooks.ResizeArrays]
    private static void ResizeArrays()
    {
        noPassiveFall = CreateSet(nameof(noPassiveFall), false);

        allowSlopedAnchor = CreateSet(nameof(allowSlopedAnchor), false);

        glowsWhenSteppedOn = CreateSet(
            nameof(glowsWhenSteppedOn), TileGlowMode.None,
            TileID.ArgonMoss, TileGlowMode.BaseSprite
        );

        stepGlowColorOverride = CreateSet(nameof(stepGlowColorOverride), null as Color?);

        return;

        static T[] CreateSet<T>(string name, T defaultState, params object[] inputs)
        {
            return TileID.Sets.Factory.CreateNamedSet(Mod, name)
                         .RegisterCustomSet(defaultState, inputs);
        }
    }

    extension(TileID.Sets)
    {
        public static bool[] NoPassiveFall => noPassiveFall;

        public static bool[] AllowSlopedAnchor => allowSlopedAnchor;
        
        public static TileGlowMode[] GlowsWhenSteppedOn => glowsWhenSteppedOn;
        
        public static Color?[] StepGlowColorOverride => stepGlowColorOverride;
    }
}
