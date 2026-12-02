using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Rosemary.Core;

public interface ISteppableTile
{
    void PlayerStep(int i, int j, Player player, TileStepCondition condition);

    void StepRecencyDecay(int i, int j, TileStepHandler.StepInfo info);
}

public enum TileStepCondition : byte
{
    OnEnter,
    OnMovement,
    OnFall,
    Constant,
}

[Autoload(Side = ModSide.Client)]
public static class TileStepHandler
{
    public sealed class StepInfo(float recency, bool colliding, int time, bool firstEnter)
    {
        public static StepInfo Recent => new(1f, true, 0, false);

        public float Recency = recency;

        public bool Colliding = colliding;

        public int Time = time;

        public bool FirstEnter = firstEnter;
    }
	
	public static readonly Dictionary<Point, StepInfo> STEP_RECENCY = [];

	[ModSystemHooks.OnWorldUnload]
	private static void UnloadWorld()
    {
        STEP_RECENCY.Clear();
    }

    [ModSystemHooks.PostUpdateEverything]
    private static void PostUpdateEverything()
    {
        // Collection should not be modified during enumeration
        var toRemove = new HashSet<Point>();

        foreach (var (pos, stepInfo) in STEP_RECENCY)
        {
            var (i, j) = pos;

            if (stepInfo.Recency <= 0f)
            {
                toRemove.Add(pos);
                continue;
            }

            if (!stepInfo.Colliding)
            {
                stepInfo.FirstEnter = false;
                stepInfo.Recency = MathF.Max(0, stepInfo.Recency - 0.02f);
            }

            stepInfo.Time++;
            stepInfo.Colliding = false;

            var tile = Framing.GetTileSafely(i, j);

            if (tile.HasTile && TileLoader.GetTile(tile.type) is ISteppableTile steppableTile)
            {
                steppableTile.StepRecencyDecay(i, j, stepInfo);
            }
        }

        foreach (var pos in toRemove)
        {
            STEP_RECENCY.Remove(pos);
        }
    }

    [ModPlayerHooks.PostUpdateMiscEffects]
	private static void PostUpdate(ModPlayer self)
	{
		var player = self.Player;

        var bottomRight = player.BottomRight;
        bottomRight.Y += 2f;

        var tiles = Collision.GetTilesIn(player.TopLeft, bottomRight);

        foreach (var (i, j) in tiles)
        {
            var tile = Framing.GetTileSafely(i, j);

            if (!tile.HasTile
             || TileLoader.GetTile(tile.type) is not ISteppableTile steppableTile)
            {
                continue;
            }

            HandleTileStep(i, j, player, steppableTile);
        }

		return;

		static void HandleTileStep(int i, int j, Player player, ISteppableTile steppableTile)
		{
			var key = new Point(i, j);
            STEP_RECENCY.TryAdd(key, StepInfo.Recent);

            var info = STEP_RECENCY[key];

            info.Recency = 1f;
            info.Colliding = true;

            if (!info.FirstEnter)
			{
				steppableTile.PlayerStep(i, j, player, TileStepCondition.OnEnter);

				if (player.velocity.Y > player.gravity)
                {
                    steppableTile.PlayerStep(i, j, player, TileStepCondition.OnFall);
                }

                info.FirstEnter = true;
			}

			steppableTile.PlayerStep(i, j, player, TileStepCondition.Constant);

			if (MathF.Abs(player.velocity.X) > 0)
            {
                steppableTile.PlayerStep(i, j, player, TileStepCondition.OnMovement);
            }
		}
	}
}