using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

public static class SeparationPuzzleValidator
{
    static void Check(bool ok,string reason)
    {
        if(!ok) throw new System.InvalidOperationException("Trust: "+reason);
    }
    [MenuItem("Tools/Mansion/Validate Thread of Trust")]
    public static void Validate()
    {
        var p=Object.FindObjectsByType<SeparationPuzzleController>(FindObjectsSortMode.None).Single();
        Check(p.mirror && p.effects && p.blind && p.frequency && p.completionAudio.clip,"Missing setup");
        Check(!p.overlay.activeSelf && !p.frequency.gameObject.activeSelf && !p.blind.gameObject.activeSelf,"Panels visible");
        var buttons=p.GetComponentsInChildren<Button>(true);
        Check(buttons.Length==8 && buttons.All(b=>b.onClick.GetPersistentEventCount()==1 && b.onClick.GetPersistentTarget(0)),"Button bindings");
        foreach(var lane in new[]{1,2})
        {
            var a=lane==1?p.lightMechanisms:p.darkMechanisms;
            var pts=lane==1?p.lightCheckpoints:p.darkCheckpoints;
            var gate=lane==1?p.lightCorridorDoors[0]:p.darkCorridorDoors[0];
            var exit=lane==1?p.lightFinalDoor:p.darkFinalDoor;
            Check(a.Length==3 && a.All(x=>x.lane==lane && x.puzzle==p && x.GetComponent<Collider>()),"Interactables");
            Check(gate.blockingCollider.enabled && exit.blockingCollider.enabled && pts[0].barrier.enabled,"Gate blockers");
            Check(gate.requiredRole==exit.requiredRole && gate.requiredRole==(lane==1?InteractionAccess.LightOnly:InteractionAccess.DarkOnly),"Lane roles");
            Check(a[0].transform.position.z<gate.transform.position.z && gate.transform.position.z<a[1].transform.position.z &&
                (lane==1?a[1].transform.position.z<pts[0].barrier.transform.position.z:a[1].transform.position.z>pts[0].transform.position.z)
                && pts[0].transform.position.z<a[2].transform.position.z && a[2].transform.position.z<exit.transform.position.z &&
                pts[1].transform.position.z>exit.transform.position.z,"Traversal order");
        }
        var s=new SeparationPuzzleData{energy=25};
        void Do(int lane,TrustAction action,int value=0)=>s.Apply(lane,action,value,s.revision,10);
        Do(1,TrustAction.Hold); Check(!s.Open(2),"Mirror bypass");
        Do(1,TrustAction.Align); Do(1,TrustAction.Align); Check(s.aligned==1,"Solo");
        Do(2,TrustAction.Align); Do(1,TrustAction.Hold); Check(s.Open(2)&&!s.Open(1),"Hold");
        Do(1,TrustAction.Release); Check(!s.Open(2),"Release");
        Do(1,TrustAction.Hold); Do(2,TrustAction.Cross); Do(1,TrustAction.Release);
        Check(s.Open(2)&&s.CanHold(2),"Latch");
        Do(2,TrustAction.Hold); Do(1,TrustAction.Cross);
        Do(1,TrustAction.Enter); Do(2,TrustAction.Enter);
        Do(1,TrustAction.Confirm); Check(s.confirmed==0,"Unstable");
        for(int i=0;i<6;i++) Do(2,TrustAction.Step,-1);
        Do(2,TrustAction.Confirm);Check(s.confirmed==0,"One contributor");
        Do(1,TrustAction.Step,1);Do(2,TrustAction.Step,1);
        Do(1,TrustAction.Confirm); Check(s.energy==49 && s.deadline==0,"Single confirmation");
        Do(2,TrustAction.Confirm); Do(1,TrustAction.Step,1);
        Check(s.confirmed==0 && s.deadline==0,"Reset");
        Do(1,TrustAction.Confirm); Do(2,TrustAction.Confirm); Do(2,TrustAction.Leave);
        Check(s.deadline==0 && s.confirmed==0,"Panel close");
        Do(2,TrustAction.Enter); Do(1,TrustAction.Confirm); Do(2,TrustAction.Confirm);
        s.Tick(12.99); Check(s.complete==0,"Early completion");
        s.Tick(13); Check(s.complete==1,"Timer");
        Do(2,TrustAction.Arrive); Check(s.arrived!=3,"Solo arrival");
        Do(1,TrustAction.Arrive); Check(s.arrived==3,"Reunion");
        Debug.Log("Thread of Trust: scene bindings and state checks passed.");
    }
}
