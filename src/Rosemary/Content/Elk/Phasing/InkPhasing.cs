using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;

namespace Rosemary.Content.Elk;

public sealed partial class InkPhasing : ModPlayer
{
    public bool Active => Main.keyState.IsKeyDown(Keys.H);
}

internal static class InkPhasingExtensions
{
    extension(Player player)
    {
        public bool Phasing => player.TryGetModPlayer<InkPhasing>(out var p) && p.Active;
    }
}