using UnityEditor;
using UnityEngine;
public static partial class ReflectionPuzzleSetup
{
    public static ReflectionPuzzleData[] Stages()
    {
        const string dir="Assets/_Game/Settings/Reflection";
        if(!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Settings","Reflection");
        var result=new ReflectionPuzzleData[3];
        for(int i=0;i<3;i++)
        {
            string path=dir+"/Stage"+(i+1)+".asset";
            var d=AssetDatabase.LoadAssetAtPath<ReflectionPuzzleData>(path);
            if(!d)
            {
                d=ScriptableObject.CreateInstance<ReflectionPuzzleData>();
                d.title=new[]{"Reflection","Contradiction","Eclipse"}[i];
                d.initial=new[]{0,85,170}[i];
                d.rows=i==0?new[]{"...#...","L1.....","....#..","...R...","..#....",".....2D","...#..."}:
                    i==1?new[]{"..#....","L1.....","...#...",".4.R.3.","..#....",".....2D","....#.."}:
                    new[]{"..#....","L1.v.2.","..#..v.",".g.R.3.","...g.#.","...4..D","..#...."};
                if(i==0) d.rows[3]=".3.R.4.";
                d.links=i==0?new int[4]:i==1?new[]{-2,0,4,0}:new[]{-2,3,4,0};
                ReflectionPuzzleValidator.Validate(d);
                AssetDatabase.CreateAsset(d,path);
            }
            else ReflectionPuzzleValidator.Validate(d);
            result[i]=d;
        }
        return result;
    }
}
