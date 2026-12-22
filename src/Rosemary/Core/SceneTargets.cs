using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rosemary.Common;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ModLoader;

namespace Rosemary.Core;

public static class SceneTargets
{
    [Autoload(Side = ModSide.Client)]
    private sealed class Data : IStatic<Data>
    {
        public static bool LoadOnMainThread => true;

        public required RenderTargetLease NonSolidTileEntities { get; init; }

        public static Data LoadData(Mod mod)
        {
            return new Data
            {
                NonSolidTileEntities = ScreenspaceTargetProvider.Shared.Create(Graphics.Device),
            };
        }

        public static void UnloadData(Data data)
        {
            data.NonSolidTileEntities.Dispose();
        }
    }

    public static RenderTarget2D NonSolidTileEntities => Data.Instance.NonSolidTileEntities.Target;

    [OnLoad(Side = ModSide.Client)]
    private static void Load()
    {
        On_TileDrawing.PostDrawTiles += PostDrawTiles_Capture;
    }

    private static void PostDrawTiles_Capture(On_TileDrawing.orig_PostDrawTiles orig, TileDrawing self, bool solidLayer)
    {
        if (solidLayer)
        {
            orig(self, solidLayer);
            return;
        }

        using (NonSolidTileEntities.Scope(clearColor: Color.Transparent))
        {
            using var _ = Main.GameViewMatrix._transformationMatrix.Override(Matrix.Identity);
            var prior = Main.Rasterizer;
            Main.Rasterizer = RasterizerState.CullCounterClockwise;
            {
                orig(self, solidLayer);
            }
            Main.Rasterizer = prior;
        }

        var sb = Main.spriteBatch;

        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
        {
            sb.Draw(NonSolidTileEntities, Vector2.Zero, Color.White);
        }
        sb.End();
    }
}
