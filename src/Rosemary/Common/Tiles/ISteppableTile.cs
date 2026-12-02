namespace Rosemary.Common.Tiles;

public interface ISteppableTile
{
	public void PlayerStep(int i, int j, Player player, TileStepCondition condition);
	public void StepRecencyDecay(int i, int j, TileStepHandler.StepInfo info);
}