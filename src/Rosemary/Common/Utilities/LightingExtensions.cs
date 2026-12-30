using Microsoft.Xna.Framework;
using Terraria;

namespace Rosemary.Common;

public static class LightingExtensions
{
    extension(Lighting)
    {
        public static void AddLight(Vector2 position, Color color)
        {
            Lighting.AddLight(position, color.ToVector3());
        }
    }
}
