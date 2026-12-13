using UnityEditor;
using UnityEngine;
using System.Linq;

public static class ResonancePuzzleValidator
{
    static void Check(bool ok,string reason)
    {
        if(!ok)throw new System.InvalidOperationException("Resonance: "+reason);
    }
    [MenuItem("Tools/Mansion/Validate Eclipse Resonance")]
    public static void Validate()
    {
        var p=Object.FindObjectsByType<ResonancePuzzleController>(FindObjectsSortMode.None).Single();
        var u=p.ui;
        Check(u.main&&!u.main.zone&&u.partner.zone&&u.slots.Length==8,"Clock visibility");
        Check(!u.overlay.activeSelf&&!u.panel.activeSelf&&!u.waiting.activeSelf&&!u.completion.activeSelf,"Initial panels");
        Check(u.button.onClick.GetPersistentTarget(0)==p&&u.button.onClick.GetPersistentMethodName(0)=="Strike","Button");
        Check(p.effects.lightCrystal.GetComponent<ResonanceInteractable>().role==CharacterRole.Light&&
            p.effects.darkCrystal.GetComponent<ResonanceInteractable>().role==CharacterRole.Dark,"Roles");
        Check(p.effects.lightEnergy.sharedMaterial&&p.effects.darkEnergy.sharedMaterial&&p.effects.post&&p.effects.audioSource.clip,"Effects");
        Check(p.exitDoor.requiredPuzzleCompletion==p && p.exitDoor.startLocked && p.exitDoor.blockingCollider.enabled &&
            !p.exitDoor.blockingCollider.isTrigger && p.onPuzzleCompleted.GetPersistentEventCount()==1 &&
            p.onPuzzleCompleted.GetPersistentTarget(0)==p.exitDoor,"Door");
        Check(p.GetComponentsInChildren<Component>(true).All(x=>x),"Missing component");
        var d=p.data;
        var r=new ResonanceRound{total=d.requiredRounds,seed=53};
        var attempts=new ResonanceAttempt[2];
        int op=0;
        double TimeAt(int lane,int cycle=0)
        {
            float period=r.Period(lane);
            return r.start+(cycle+(period>0?r.Target(lane):360-r.Target(lane))/360.0)*Mathf.Abs(period);
        }
        bool Press(int lane,double time,int id)=>r.Strike(lane,id,++op,time,time+.15,d,ref attempts[lane-1]);
        r.Ready(1,true,0,d);Check(!r.Playing,"Solo start");
        r.Ready(2,true,1,d);Check(r.Playing,"Ready");
        for(int i=0;i<d.requiredRounds;i++)
        {
            int id=r.id;
            Check(!Press(1,r.start,id)&&!Press(1,TimeAt(1),id)&&r.progress==i,"Miss or spam");
            Check(!Press(2,TimeAt(2),id-1),"Stale request");
            if(r.Final)
            {
                Check(Press(1,TimeAt(1,1),id),"First final");
                r.Expire(r.first+d.finalTolerance+d.latencyAllowance+.1,d);
                Check(r.progress==i&&r.success==0,"Final expiry");
                id=r.id;
            }
            double a=TimeAt(1,1),b=TimeAt(2,1)+(r.Final?.45:0);
            int first=a<=b?1:2;
            Check(Press(first,System.Math.Min(a,b),id)&&!Press(first,System.Math.Min(a,b),id)&&r.progress==i,"Duplicate");
            if(i==1)
            {
                r.Ready(2,false,b+1,d);Check(!r.Playing&&r.progress==i&&r.success==0,"Pause");
                r.Ready(2,true,b+2,d);id=r.id;
                Check(Press(1,TimeAt(1),id),"Resume");first=1;b=TimeAt(2,1);a=b;
            }
            Check(Press(3-first,System.Math.Max(a,b),id)&&r.progress==i+1,"Advance "+i);
        }
        Check(r.Complete&&!Press(2,r.start,r.id),"Completion");
        Debug.Log("Resonance: bindings and full timing simulation passed.");
    }
}
