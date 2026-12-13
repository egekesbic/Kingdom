using UnityEngine;
public static class EclipsePurificationController
{
    public static void Transfer(ref WardenState s,int lane,double now)
    {
        if(lane==1) s.lightEnergy=s.lightEnergy%100+20;
        else s.darkEnergy=s.darkEnergy%100+20;
        bool balanced=Mathf.Min(s.lightEnergy,s.darkEnergy)>=60 && Mathf.Abs(s.lightEnergy-s.darkEnergy)<=10;
        s.balanceEnd=balanced?now+5:0;
    }
}
