using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;

namespace Rosemary.Content.Elk;

public sealed partial class InkPhasing : ModPlayer
{
    public static bool Active { get; set; }

    [ScreenFilter(EffectPriority.VeryHigh)]
    private static bool PhasingFilter(SpriteBatch sb, GraphicsDevice device, RenderTarget2D screen, RenderTarget2D screenSwap)
    {
        if (Main.gameMenu)
        {
            return false;
        }

        device.SetRenderTarget(screenSwap);
        device.Clear(Color.Transparent);

        sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
        {
            sb.Draw(screen, Vector2.Zero, Color.Gray);
        }
        sb.End();

        using var lease = ScreenspaceTargetProvider.Shared.Create(device, (w, h) => (w / 2, h / 2));

        using (lease.Scope(clearColor: Color.Transparent))
        {
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
            {
                var effect = Assets.Elk.InkPhasingSwirl.CreateInkPhasingSwirlShader();

                var position = Main.tileTarget.Position - Main.screenPosition;
                var size = Main.tileTarget.Texture.Size();

                position *= 0.5f;
                size *= 0.5f;

                var dest = new Rectangle((int)position.X, (int)position.Y, (int)size.X, (int)size.Y);

                effect.Parameters.Source = new Vector4(position.X, position.Y, size.X, size.Y);
                effect.Parameters.PlayerCenter = (Main.LocalPlayer.Center - Main.screenPosition) * 0.5f;
                effect.Parameters.Scale = 0.23f;
                effect.Parameters.Intensity = 40f;
                effect.Parameters.WorldPosition = Main.screenPosition * 0.5f;
                effect.Parameters.Time = Main.GlobalTimeWrappedHourly;

                effect.Apply();

                sb.Draw(Main.tileTarget.Texture, dest, Color.White);
            }
            sb.End();
        }

        sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
        {
            var effect = Assets.Elk.InkPhasingTile.CreateInkPhasingTileShader();

            var dest = device.Viewport.Bounds;

            effect.Parameters.Source = dest.Size();
            effect.Parameters.PlayerCenter = Main.LocalPlayer.Center - Main.screenPosition;
            effect.Parameters.InnerColor = Color.White.ToVector4();

            effect.Apply();

            sb.Draw(lease.Target, dest, Color.White);
        }
        sb.End();

        return true;
    }
}