using Unity.Netcode;
using UnityEngine;

public struct ResonanceRound : INetworkSerializeByMemcpy
{
    public int id,progress,ready,success,total,seed;
    public double start,first;
    public float lightPeriod,darkPeriod,lightTarget,darkTarget,width;
    public bool Complete=>total>0&&progress>=total;
    public bool Final=>progress==total-1;
    public bool Playing=>ready==3&&!Complete;
    public float Target(int lane)=>lane==1?lightTarget:darkTarget;
    public float Period(int lane)=>lane==1?lightPeriod:darkPeriod;
    public void Ready(int lane,bool active,double now,ResonancePuzzleData data)
    {
        if(Complete) return;
        int next=active?ready|lane:ready&~lane;
        if(next==ready) return;
        ready=next;
        Restart(now,data);
    }
    public void Restart(double now,ResonancePuzzleData d)
    {
        id++;success=0;first=0;start=now+d.transitionDuration;
        bool intro=progress==0,advanced=progress>=3;
        float period=Final||intro?d.introductionPeriod:advanced?d.advancedPeriod:d.normalPeriod;
        lightPeriod=!Final&&advanced&&progress%2==1?-period:period;
        darkPeriod=Final?period:intro?period:period*d.partnerPeriodMultiplier*(advanced&&progress%2==0?-1:1);
        width=Final?d.finalWindow:intro?d.introductionWindow:advanced?d.advancedWindow:d.normalWindow;
        // Offset targets away from the twelve o'clock starting position.
        lightTarget=Final?240:95+Mathf.Repeat(seed+progress*83,195);
        darkTarget=Final?lightTarget:95+Mathf.Repeat(seed+progress*83+98,195);
    }
    public void Expire(double now,ResonancePuzzleData d)
    {
        if(Playing&&Final&&success!=0&&now>first+d.finalTolerance+d.latencyAllowance)
            Restart(now,d);
    }
    public bool Strike(int lane,int round,int operation,double stamp,double now,
        ResonancePuzzleData data,ref ResonanceAttempt attempt)
    {
        if(!Playing||round!=id||(success&lane)!=0||operation<=attempt.operation||
            double.IsNaN(stamp)||stamp<start||stamp>now+.08||stamp<now-data.latencyAllowance) return false;
        int pass=ResonanceTimingEvaluator.Pass(this,lane,stamp);
        if(attempt.round==id&&(stamp<attempt.unlock||attempt.pass==pass))return false;
        attempt=new ResonanceAttempt{round=id,operation=operation,pass=pass,unlock=stamp+data.failedInputCooldown};
        if(!ResonanceTimingEvaluator.Hit(this,lane,stamp)) return false;
        if(success==0) first=stamp;
        else if(Final&&(System.Math.Abs(stamp-first)>data.finalTolerance||
            pass!=ResonanceTimingEvaluator.Pass(this,lane,first))) return false;
        success|=lane;
        if(success==3)
        {
            progress++;
            Restart(now,data);
        }
        return true;
    }
}
public struct ResonanceAttempt
{
    public int round,operation,pass;
    public double unlock;
}
public static class ResonanceTimingEvaluator
{
    public static float Angle(ResonanceRound r,int lane,double now)=>
        Mathf.Repeat((float)(System.Math.Max(0,now-r.start)/r.Period(lane)*360),360);
    public static int Pass(ResonanceRound r,int lane,double now)=>
        (int)System.Math.Floor((now-r.start)/Mathf.Abs(r.Period(lane)));
    public static bool Hit(ResonanceRound r,int lane,double now)=>
        now>=r.start && Mathf.Abs(Mathf.DeltaAngle(Angle(r,lane,now),r.Target(lane)))<=r.width*.5f;
}
