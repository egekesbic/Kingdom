using Unity.Netcode;
using UnityEngine;

public enum EclipseBossState { Idle, Introduction, BrokenSeal, EclipsePulse, Purification, Defeated, Resetting }
public enum WardenAction { Crystal, Hit, Revive, Restore, Withdraw }
public enum EclipseHazard { Radial, Reflection, Marks, Window, Rest }

public struct WardenState : INetworkSerializeByMemcpy
{
    public EclipseBossState phase,retry;
    public EclipseHazard pattern;
    public int epoch,cycle,seals,links,contributions,light,dark,lightEnergy,darkEnergy,ready,restored,activation,actor;
    public double since,start,balanceEnd,lightImmune,darkImmune;
    public Vector3 markA,markB;
    public int Charges(int lane)=>lane==1?light:dark;
    public bool Active=>phase==EclipseBossState.BrokenSeal||phase==EclipseBossState.EclipsePulse||phase==EclipseBossState.Purification;
    public bool CanUse(int lane)
    {
        if(Charges(lane)==0) return false;
        switch(phase)
        {
            case EclipseBossState.BrokenSeal:return seals<4&&lane==1+seals%2;
            case EclipseBossState.EclipsePulse:return pattern==EclipseHazard.Window&&(contributions&lane)==0;
            case EclipseBossState.Purification:return ready==0;
            default:return false;
        }
    }

    public void Begin(EclipseBossState next,double now)
    {
        phase=next; epoch++; since=start=now;
        contributions=cycle=ready=restored=0;
        balanceEnd=0;
        pattern=EclipseHazard.Rest;
        if(next==EclipseBossState.Introduction||next==EclipseBossState.Resetting)
        {
            light=dark=3;
            lightImmune=darkImmune=0;
        }
        if(next==EclipseBossState.BrokenSeal) seals=0;
        if(next==EclipseBossState.EclipsePulse) links=0;
        if(next==EclipseBossState.Purification) lightEnergy=darkEnergy=0;
    }

    public void Apply(int lane,WardenAction action,double now)
    {
        if(!Active) return;
        if(action==WardenAction.Hit)
        {
            if(pattern!=EclipseHazard.Rest&&pattern!=EclipseHazard.Window)
                EclipseStabilityController.Hit(ref this,lane,now);
            return;
        }
        if(Charges(lane)==0) return;
        if(action==WardenAction.Revive) EclipseStabilityController.Revive(ref this,3-lane,now);
        if(ready!=0)
        {
            if(action==WardenAction.Restore) restored|=lane;
            if(action==WardenAction.Withdraw) restored&=~lane;
            return;
        }
        if(action!=WardenAction.Crystal||!CanUse(lane)) return;
        activation++; actor=lane;
        switch(phase)
        {
            case EclipseBossState.BrokenSeal:
                if(++seals==4) Begin(EclipseBossState.EclipsePulse,now);
                break;
            case EclipseBossState.EclipsePulse:
                contributions|=lane;
                if(contributions==3)
                {
                    if(++links==3) Begin(EclipseBossState.Purification,now);
                    else Next(EclipseHazard.Rest,now);
                }
                break;
            case EclipseBossState.Purification:EclipsePurificationController.Transfer(ref this,lane,now);break;
        }
    }
    public void Next(EclipseHazard next,double now)
    {
        pattern=next; start=now; epoch++; contributions=0;
    }
    public void Tick(double now,EclipseBossPatternData data,Vector3 a,Vector3 b)
    {
        switch(phase)
        {
            case EclipseBossState.Introduction:
                if(now-since>=5) Begin(EclipseBossState.BrokenSeal,now);
                break;
            case EclipseBossState.Resetting:
                if(now-since>=3) Begin(retry,now);
                break;
            case EclipseBossState.BrokenSeal:
            case EclipseBossState.EclipsePulse:
                bool pulse=phase==EclipseBossState.EclipsePulse;
                if(pattern==EclipseHazard.Rest && now-start>=data.rest)
                {
                    markA=a; markB=b;
                    Next(pulse?(EclipseHazard)(cycle++%3):EclipseHazard.Marks,now);
                }
                else if(pattern==EclipseHazard.Window && now-start>=data.window) Next(EclipseHazard.Rest,now);
                else if(pattern!=EclipseHazard.Window && pattern!=EclipseHazard.Rest && now-start>=data.warning+data.Duration(pattern))
                    Next(pulse?EclipseHazard.Window:EclipseHazard.Rest,now);
                break;
            case EclipseBossState.Purification:
                if(balanceEnd>0 && now>=balanceEnd) { ready=1; balanceEnd=0; epoch++; }
                if(ready!=0 && restored==3) Begin(EclipseBossState.Defeated,now);
                break;
        }
    }
}
