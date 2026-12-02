using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Common.Tiles;

public static class TileStepHandler
{
	public record struct StepInfo(float Recency, bool Colliding, int Time, bool FirstEnter);
	
	private static Dictionary<Point, StepInfo> stepRecency = new();

	public static Dictionary<Point, StepInfo> StepRecency => stepRecency;

	[ModSystemHooks.OnWorldUnload]
	private static void UnloadWorld() => stepRecency = new();
	
	[ModPlayerHooks.PostUpdateMiscEffects]
	private static void PostUpdate(ModPlayer self)
	{
		var player = self.Player;

		foreach (var s in StepRecency)
		{
			if (s.Value.Recency <= 0f)
			{
				StepRecency.Remove(s.Key);
				continue;
			}

			var stepInfo = StepRecency[s.Key];
			if (!stepInfo.Colliding)
			{
				stepInfo.FirstEnter = false;
				stepInfo.Recency = MathF.Max(0, stepInfo.Recency - 0.02f);
			}

			stepInfo.Time++;
			stepInfo.Colliding = false;
			StepRecency[s.Key] = stepInfo;

			var tile = Main.tile[s.Key.X, s.Key.Y];
			if (tile.HasTile && TileLoader.GetTile(tile.type) is ISteppableTile steppableTile)
				steppableTile.StepRecencyDecay(s.Key.X, s.Key.Y, StepRecency[s.Key]);
		}

		for (var ii = -1; ii < 2; ii++)
		for (var jj = 0; jj < 2; jj++)
		{
			var i = (int)(player.Bottom.X / 16f) + ii;
			var j = (int)(player.Bottom.Y / 16f) + jj;

			var tile = Main.tile[i, j];
			if (!tile.HasTile || TileLoader.GetTile(tile.type) is not ISteppableTile steppableTile)
				continue;

			HandleTileStep(i, j, player, steppableTile);
		}

		return;

		static void HandleTileStep(int i, int j, Player player, ISteppableTile steppableTile)
		{
			var key = new Point(i, j);
			if (StepRecency.ContainsKey(key))
				StepRecency[key] = StepRecency[key] with { Recency = 1f, Colliding = true };
			else
				StepRecency.Add(key, new StepInfo(1, true, 0, false));

			if (!StepRecency[key].FirstEnter)
			{
				steppableTile.PlayerStep(i, j, player, TileStepCondition.OnEnter);

				if (player.velocity.Y > 0)
					steppableTile.PlayerStep(i, j, player, TileStepCondition.OnFall);

				StepRecency[key] = StepRecency[key] with { FirstEnter = true };
			}

			steppableTile.PlayerStep(i, j, player, TileStepCondition.Constant);

			if (MathF.Abs(player.velocity.X) > 0)
				steppableTile.PlayerStep(i, j, player, TileStepCondition.OnMovement);
		}
	}
}