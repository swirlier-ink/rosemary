using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using Rosemary.Core;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using Rosemary.Common;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.Graphics.Effects;
using Terraria.ID;

namespace Rosemary.Content.Elk;

partial class InkPhasing
{
    public bool Active => Main.keyState.IsKeyDown(Keys.H);

    public override void PostUpdateBuffs()
    {
        Player.invis |= Active;
    }

    public override void PreUpdate()
    {
        if (Active)
        {
            Player.releaseMapStyle = false;
        }
    }

    [OnLoad]
    private static void Load_Visual()
    {
        // Fixes issues with unlit tiles using the black pixel texture whilst ink phasing
        IL_TileDrawing.DrawSingleTile += DrawSingleTile_DrawBlackEdges;
    }

#region Misc Visual
    [GlobalNPCHooks.PreDraw]
    private static bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        return !Main.LocalPlayer.GetModPlayer<InkPhasing>().Active;
    }

    private static void DrawSingleTile_DrawBlackEdges(ILContext il)
    {
        var c = new ILCursor(il);

        var iIndex = ParameterIndex.Invalid;
        var jIndex = ParameterIndex.Invalid;

        var skipDrawIndex = VariableIndex.Invalid;
        var visibleIndex = VariableIndex.Invalid;

        c.GotoNext(
            i => i.MatchLdarg(out iIndex),
            i => i.MatchLdarg(out jIndex),
            i => i.MatchCall<DrawBlackHelper>(nameof(DrawBlackHelper.DrawBlack))
        );

        c.GotoPrev(
            MoveType.Before,
            i => i.MatchLdloc(out visibleIndex),
            i => i.MatchAnd()
        );

        c.GotoPrev(
            MoveType.After,
            i => i.MatchLdloc(out skipDrawIndex)
        );

        c.EmitLdloc(visibleIndex);
        c.EmitLdarg(iIndex);
        c.EmitLdarg(jIndex);
        c.EmitStaticDelegateUnsafe(ShouldDrawTile);

        c.EmitStloc(skipDrawIndex);
        c.EmitLdloc(skipDrawIndex);
    }

    private static bool ShouldDrawTile(bool draw, bool visible, int i, int j)
    {
        if (draw || !visible)
        {
            return draw;
        }

        return !BlocksLight(Main.tile[i, j])
            || !BlocksLight(Main.tile[int.Min(i + 1, Main.tile.Width - 1), j])
            || !BlocksLight(Main.tile[int.Max(i - 1, 0), j])
            || !BlocksLight(Main.tile[i, int.Min(j + 1, Main.tile.Height - 1)])
            || !BlocksLight(Main.tile[i, int.Max(j - 1, 0)]);

        static bool BlocksLight(Tile tile)
        {
            if (tile.HasTile
             && Main.tileBlockLight[tile.type]
             && Main.tileSolid[tile.type]
             && tile.BlockType == BlockType.Solid)
            {
                return true;
            }

            return false;
        }
    }
#endregion

#region Filter
    [ScreenFilter(EffectPriority.VeryHigh)]
    private static bool PhasingFilter(SpriteBatch sb, GraphicsDevice device, RenderTarget2D screen, RenderTarget2D screenSwap)
    {
        if (Main.gameMenu
         || !Main.LocalPlayer.GetModPlayer<InkPhasing>().Active)
        {
            return false;
        }

        device.SetRenderTarget(screenSwap);
        device.Clear(Color.Transparent);

        using var solidTarget = ScreenspaceTargetProvider.Shared.Create(device);

        using (solidTarget.Scope(clearColor: Color.Transparent))
        {
            DrawSolid(sb, device);
        }

        using (screen.Scope(clearColor: Color.Transparent))
        {
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);

            var effect = Assets.Elk.InkPhasingSwirl.CreateInkPhasingSwirlShader();

            effect.Parameters.Source = new Vector4(0, 0, solidTarget.Target.Width, solidTarget.Target.Height);
            effect.Parameters.PlayerCenter = (Main.LocalPlayer.Center - Main.screenPosition);
            effect.Parameters.Scale = 0.23f;
            effect.Parameters.Intensity = 50f;
            effect.Parameters.WorldPosition = Main.screenPosition;
            effect.Parameters.Time = Main.GlobalTimeWrappedHourly;
            effect.Parameters.Distance = 1100f;

            effect.Apply();

            sb.Draw(solidTarget.Target, Vector2.Zero, Color.White);

            sb.End();
        }

        sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
        {
            var effect = Assets.Elk.InkPhasingCosposite.CreateInkPhasingCospositeShader();

            var dest = device.Viewport.Bounds;

            effect.Parameters.Source = dest.Size();
            effect.Parameters.PlayerCenter = Main.LocalPlayer.Center - Main.screenPosition;
            effect.Parameters.InnerColor = new Color(255, 11, 255).ToVector4();
            effect.Parameters.OuterColor = new Color(20, 4, 251).ToVector4();
            effect.Parameters.SolidColor = new Color(7, 2, 35).ToVector4();
            effect.Parameters.WorldPosition = Main.screenPosition;
            effect.Parameters.Time = Main.GlobalTimeWrappedHourly;
            effect.Parameters.Zoom = 1f / Main.GameZoomTarget;
            effect.Parameters.Distance = 2100f;

            effect.Parameters.Noise = new HlslSampler2D
            {
                Texture = Assets.Noise.MulticoloredNoise.Asset.Value,
                Sampler = SamplerState.LinearWrap,
            };

            effect.Apply();

            sb.Draw(screen, dest, Color.White);
        }
        sb.End();

        return true;
    }

    private static void DrawSolid(SpriteBatch sb, GraphicsDevice device)
    {
        sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
        {
            sb.Draw(Main.wallTarget.Texture, Main.wallTarget.Position - Main.screenPosition, Color.White * 0.45f);

            sb.Draw(Main.tile2Target.Texture, Main.tile2Target.Position - Main.screenPosition, Color.White * 0.2f);
            sb.Draw(SceneTargets.NonSolidTileEntities, Vector2.Zero, Color.White * 0.2f);

            sb.Draw(Main.tileTarget.Texture, Main.tileTarget.Position - Main.screenPosition, Color.White);
            sb.Draw(Main.waterTarget.Texture, Main.waterTarget.Position - Main.screenPosition, Color.White);
        }
        sb.End();

        var prior = Main.Rasterizer;
        Main.Rasterizer = RasterizerState.CullCounterClockwise;
        {
            var players = Main.player.Where(p => p.active && p.GetModPlayer<InkPhasing>().Active);
            foreach (var player in players)
            {
                player.invis = false;

                var position = player.position + player.netOffset + new Vector2(0f, player.gfxOffY);

                sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Matrix.Identity);
                {
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, player, position, player.fullRotation, player.fullRotationOrigin);
                }
                sb.End();

                player.invis = true;
            }
        }
        Main.Rasterizer = prior;
    }
#endregion
}