using UnityEditor;
using System;
using System.Linq;
using static ChroniclePuzzleData;

public static class ChroniclePuzzleValidator
{
    [MenuItem("Tools/Mansion/Validate Lost Chronicle")]
    public static string Check()
    {
        return Validate(AssetDatabase.LoadAssetAtPath<ChroniclePuzzleData>("Assets/_Game/Settings/LostChronicle.asset"));
    }
    public static string Validate(ChroniclePuzzleData data)
    {
        if(!data || data.solution.Length!=6||data.solution.Distinct().Count()!=6||
            data.events.Length!=6||data.events.Select(e=>e.id).Distinct().Count()!=6||
            data.evidence.Length!=6||data.evidence.Select(e=>e.evidenceId).Distinct().Count()!=6||
            data.evidence.Count(e=>e.requiredCharacterRole==CharacterRole.Light)!=3)
            throw new Exception("Invalid chronicle configuration");
        int total=0,light=0,dark=0,both=0;
        var order=new int[6];
        void Visit(int depth,int mask,int board)
        {
            if(depth<6)
            {
                for(int id=0;id<6;id++)
                {
                    if((mask&(1<<id))!=0) continue;
                    order[id]=depth;
                    Visit(depth+1,mask|(1<<id),Swap(board,id,depth+6));
                }
                return;
            }
            total++;
            bool l=order[0]<order[2] && order[3]==order[0]+3 && order[1]<order[2];
            bool d=order[4]==order[3]+1 && order[5]==5 && order[1]!=0;
            if(l) light++;
            if(d) dark++;
            if(l&&d) both++;
            if((ChroniclePuzzleData.Score(board)==6)!=(l&&d)||!Filled(board)||data.Matches(board)!=(l&&d)) throw new Exception("Clues disagree with solution");
        }
        Visit(0,0,Start);
        string report=$"Chronicle: {total} orders, Light {light}, Dark {dark}, combined {both}";
        if(total!=720||both!=1||light<2||dark<2) throw new Exception(report);
        UnityEngine.Debug.Log(report);
        return report;
    }
}
