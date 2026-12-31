using GoldMeridian.CodeAnalysis;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.ModLoader;

namespace Rosemary.Content.Elk;

partial class InkPhasing
{
    private static int healthBarLength;

    public bool Incorrect { get; set; }

    [OnLoad]
    private static void Load_Incorrect()
    {

    }
}