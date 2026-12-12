using System.Collections.Generic;

public sealed class ReflectionBeamSolver
{
    readonly HashSet<int> visited = new();
    public readonly List<int> path = new();
    public bool Connected {get; private set;}

    // Directional prisms send any incident ray toward their marked edge.
    public bool Trace(ReflectionPuzzleData data,int bits,bool dark)
    {
        path.Clear();
        visited.Clear();
        Connected=false;
        int cell=data.Find(dark?'D':'L'), dir=dark?3:1, w=data.Width;
        path.Add(cell);
        while(visited.Add(cell*4+dir))
        {
            if((dir==1 && cell%w==w-1)||(dir==3 && cell%w==0)) break;
            cell+=dir switch {0=>-w,1=>1,2=>w,_=>-1};
            if(cell<0 || cell>=data.Count) break;
            path.Add(cell);
            char c=data.At(cell);
            if(c=='R') return Connected=true;
            if(c=='#'||c==(dark?'v':'g')||c=='L'||c=='D') break;
            if(c>='1'&&c<='4') dir=ReflectionMirrorState.Facing(bits,c-'1',dark);
        }
        return false;
    }
}
