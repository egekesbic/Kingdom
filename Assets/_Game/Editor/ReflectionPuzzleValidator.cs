using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class ReflectionPuzzleValidator
{
    [MenuItem("Tools/Mansion/Validate Reflections")]
    public static void ValidateAll()
    {
        foreach(string guid in AssetDatabase.FindAssets("t:ReflectionPuzzleData"))
            Validate(AssetDatabase.LoadAssetAtPath<ReflectionPuzzleData>(AssetDatabase.GUIDToAssetPath(guid)));
    }

    public static void Validate(ReflectionPuzzleData d)
    {
        string map=string.Concat(d.rows);
        foreach(char c in "LD1234R")
            if(map.IndexOf(c)<0||map.IndexOf(c)!=map.LastIndexOf(c)) throw new System.Exception("Invalid symbol "+c);
        foreach(string row in d.rows) if(row.Length!=d.Width) throw new System.Exception("Uneven rows");
        if(d.links.Length!=4||d.initial<0||d.initial>255) throw new System.Exception("Invalid controls");
        for(int i=0;i<4;i++) if(Mathf.Abs(d.links[i])>4||Mathf.Abs(d.links[i])==i+1) throw new System.Exception("Invalid link");
        var light=new ReflectionBeamSolver();
        var dark=new ReflectionBeamSolver();
        for(int mode=0;mode<3;mode++)
        {
            var routes=new Dictionary<int,string>{{d.initial,""}};
            var q=new Queue<int>();
            q.Enqueue(d.initial);
            string solution=null;
            int wins=0;
            while(q.Count>0)
            {
                int state=q.Dequeue();
                if(light.Trace(d,state,false)&&dark.Trace(d,state,true))
                {
                    if(state==d.initial||mode!=0) throw new System.Exception(d.title+" solved at reset or solo");
                    solution??=routes[state];
                    wins++;
                }
                for(int id=0;id<4;id++)
                {
                    if(mode!=0 && id%2!=mode-1) continue;
                    for(int delta=-1;delta<=1;delta+=2)
                    {
                        int next=ReflectionMirrorState.Move(d,state,id,delta);
                        if(ReflectionMirrorState.Move(d,next,id,-delta)!=state) throw new System.Exception("Irreversible link");
                        if(routes.ContainsKey(next)) continue;
                        routes[next]=routes[state]+" M"+(id+1)+((id%2==0?delta:-delta)>0?" right":" left");
                        q.Enqueue(next);
                    }
                }
            }
            if(mode==0 && wins==0) throw new System.Exception(d.title+" unreachable");
            Debug.Log($"{d.title} BFS {new[]{"both","Light","Dark"}[mode]}: {routes.Count} reachable, {wins} solutions.{solution}");
        }
    }
}
