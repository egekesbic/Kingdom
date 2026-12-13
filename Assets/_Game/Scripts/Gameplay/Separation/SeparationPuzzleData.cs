using Unity.Netcode;
using UnityEngine;

public enum TrustSymbol { Sun, Moon, Eclipse }
public enum TrustAction { Align, Hold, Release, Cross, Enter, Leave, Step, Confirm, Arrive }

public struct SeparationPuzzleData : INetworkSerializeByMemcpy
{
    public int contributors,aligned, holds, crossed, panels, confirmed, energy, revision, arrived, complete;
    public double deadline;
    public bool Stable => energy >= 47 && energy <= 53;
    public bool Open(int lane) => (crossed & lane)!=0 || (holds & (3-lane))!=0;
    public bool CanHold(int lane) => aligned==3 && crossed==(lane==1?0:2);

    // One atomic snapshot. 1 = Light, 2 = Dark, 3 = both.
    public void Apply(int lane, TrustAction action, int value, int version, double now)
    {
        if(complete!=0)
        {
            if(action==TrustAction.Arrive) arrived|=lane;
            return;
        }
        if(action==TrustAction.Release) holds&=~lane;
        if(action==TrustAction.Align) aligned|=lane;
        if(action==TrustAction.Hold && CanHold(lane)) holds|=lane;
        // The owner checkpoint is armed only by a physically open barrier.
        if(action==TrustAction.Cross && CanHold(3-lane))
        {
            crossed|=lane;
            holds=0;
        }
        if(crossed!=3) return;
        if(action==TrustAction.Enter) panels|=lane;
        if(action==TrustAction.Leave)
        {
            panels&=~lane;
            ResetBalance();
        }
        if((panels&lane)==0) return;
        if(action==TrustAction.Step && (value==1||value==-1))
        {
            int target=Mathf.Clamp(energy+(lane==1?4:-4)*value,0,100);
            if(target==energy) return;
            energy=target;
            contributors|=lane;
            ResetBalance();
        }
        if(action==TrustAction.Confirm && Stable && contributors==3 && version==revision)
        {
            confirmed|=lane;
            if(confirmed==3 && panels==3 && deadline==0) deadline=now+3;
        }
    }

    public void ResetBalance() { confirmed=0; deadline=0; revision++; }
    public void Tick(double now)
    {
        if(deadline>0 && now>=deadline && confirmed==3 && panels==3 && Stable)
        {
            complete=1;
            deadline=0;
            panels=0;
        }
    }
}
