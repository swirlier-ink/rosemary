using Microsoft.Xna.Framework;
using MonoMod.Cil;
using Rosemary.Common;
using Rosemary.Core;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Drawing;
using Terraria.ID;

namespace Rosemary.Content.Misc;

public static partial class MiscTileSets
{
	public enum TileGlowMode : byte
	{
		None,
		BaseSprite,
		GlowMask,
	}
	
	[OnLoad]
	private static void Load_TileGlow()
	{
        // IL_TileDrawing.DrawSingleTile += DrawSingleTile_Glow;
    }

    private static void DrawSingleTile_Glow(ILContext il)
	{
		var c = new ILCursor(il);

		var tileDrawInfoIndex = VariableIndex.Invalid;
		var highlightTextureIndex = VariableIndex.Invalid;

        var screenPositionIndex = ParameterIndex.Invalid;
        var screenOffsetIndex = ParameterIndex.Invalid;
        var tileXIndex = ParameterIndex.Invalid;
        var tileYIndex = ParameterIndex.Invalid;

		var rectangleIndex = VariableIndex.Invalid;
        var vectorIndex = VariableIndex.Invalid;

        c.GotoNext(
            MoveType.After,
            i => i.MatchNewobj<TileDrawInfo>(),
            i => i.MatchStloc(out tileDrawInfoIndex)
        );

        c.GotoNext(
            MoveType.After,
            i => i.MatchCall<TileDrawing>(nameof(TileDrawing.GetTileDrawTexture))
        );

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdnull(),
            i => i.MatchStloc(out highlightTextureIndex)
        );

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdarg(out screenPositionIndex),
            i => i.MatchLdarg(out screenOffsetIndex),
            i => i.MatchLdarg(out tileXIndex),
            i => i.MatchLdarg(out tileYIndex),
            i => i.MatchLdloc(tileDrawInfoIndex),
            i => i.MatchLdloc(out rectangleIndex),
            i => i.MatchLdloc(out vectorIndex),
            i => i.MatchCall<TileDrawing>(nameof(TileDrawing.DrawBasicTile))
        );
		
		c.EmitLdarg(screenPositionIndex);
		c.EmitLdarg(screenOffsetIndex);
		c.EmitLdarg(tileXIndex);
		c.EmitLdarg(tileYIndex);
		c.EmitLdloc(tileDrawInfoIndex);
		c.EmitLdloc(rectangleIndex);
		c.EmitLdloc(vectorIndex);

		c.EmitDelegate(DrawBaseSprite);
		
		c.GotoNext(MoveType.Before, i => i.MatchLdloc(highlightTextureIndex));
		
		// glow mask
	}

	private static void DrawBaseSprite(Vector2 screenPosition, Vector2 screenOffset, int tileX, int tileY, TileDrawInfo drawData, Rectangle normalTileRect, Vector2 normalTilePosition)
	{
		var type = drawData.typeCache;
		if (!TileID.Sets.GlowsWhenSteppedOn[type].HasFlag(TileGlowMode.BaseSprite)
         || !TileStepHandler.STEP_RECENCY.TryGetValue(new(tileX, tileY), out var step))
        {
            return;
        }
		
		Main.NewText("??");
		
		var color = drawData.finalColor;
		drawData.finalColor = (TileID.Sets.StepGlowColorOverride[type] ?? Color.Red with { A = 0 }) * step.Recency;

		TileDrawing.Instance.DrawBasicTile(screenPosition, screenOffset, tileX, tileY, drawData, normalTileRect, normalTilePosition);
		
		drawData.finalColor = color;
	}
}