public static class EclipseStabilityController
{
    public static void Hit(ref WardenState s,int lane,double now)
    {
        if(s.Charges(lane)==0 || now<(lane==1?s.lightImmune:s.darkImmune)) return;
        if(lane==1){s.light--;s.lightImmune=now+3;}
        else {s.dark--;s.darkImmune=now+3;}
        if(s.light+s.dark==0)
        {
            s.retry=s.phase;
            s.Begin(EclipseBossState.Resetting,now);
        }
    }
    public static void Revive(ref WardenState s,int lane,double now)
    {
        if(s.Charges(lane)!=0) return;
        if(lane==1){s.light=1;s.lightImmune=now+5;}
        else {s.dark=1;s.darkImmune=now+5;}
    }
}
