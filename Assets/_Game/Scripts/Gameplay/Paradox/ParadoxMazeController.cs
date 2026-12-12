using UnityEngine;

public sealed class ParadoxMazeController
{
    private int resetId = -1;
    private int safe;
    public int Position { get; private set; }

    public void Refresh(ParadoxController.Timeline state, ParadoxPuzzleData data)
    {
        if (resetId != state.ResetId)
        {
            resetId = state.ResetId;
            Position = safe = data.Start;
        }
        else if (!Walkable(data.Tile(Position), state.Gates, data.RequiredGates))
            Position = safe;
    }

    public bool TryMove(int next, ParadoxController puzzle)
    {
        if (!puzzle.IsSpawned || puzzle.Complete) return false;
        var state = puzzle.State;
        var data = puzzle.StageData(state.Stage);
        Refresh(state, data);
        if (next < 0 || next >= data.Width * data.Height ||
            Mathf.Abs(next % data.Width - Position % data.Width) +
            Mathf.Abs(next / data.Width - Position / data.Width) != 1) return false;

        char tile = data.Tile(next);
        if (!Walkable(tile, state.Gates, data.RequiredGates)) return false;
        if (tile == 'E') { puzzle.ReachExit(); return true; }
        Position = next;
        if (tile == '.' || tile == 'S') safe = next;
        return true;
    }

    public static bool Walkable(char tile, int gates, int required) => tile switch
    {
        '#' => false,
        'X' or 'E' => (gates & required) == required,
        >= '1' and <= '6' => (gates & (1 << (tile - '1'))) != 0,
        _ => true
    };
}
