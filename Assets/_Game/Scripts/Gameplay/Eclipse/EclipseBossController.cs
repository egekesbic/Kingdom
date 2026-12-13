using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public sealed class EclipseBossController : NetworkBehaviour
{
    public SeparationPuzzleController separation;
    public RoleRestrictedDoor lightEntranceDoor,darkEntranceDoor;
    public EclipseBossPatternController patterns;
    public EclipseBossVisualEffects effects;
    public EclipseBossUI hud;
    public EclipseEndingController ending;
    public UnityEvent onBossCompleted=new();
    readonly NetworkVariable<WardenState> snapshot=new();
    public WardenState State=>snapshot.Value;
    public int Lane=>IsHost?1:2;
    public bool Rescuing {get;private set;}
    Transform light,dark;
    bool won,started;
    double nextSearch;
    int prompt=-1;

    public override void OnNetworkSpawn()
    {
        snapshot.OnValueChanged+=Changed;
        Changed(default,State);
    }
    public override void OnNetworkDespawn()
    {
        snapshot.OnValueChanged-=Changed;
        patterns.Clear();
        effects.StopEffects();
        if(started)
        {
            lightEntranceDoor.enabled=darkEntranceDoor.enabled=true;
            foreach(var line in separation.energyLines) line.enabled=separation.Done;
        }
        if(started && (!won || !ending.victory.activeSelf)) ending.ReturnToMenu();
    }
    bool Players(double now)
    {
        if(light&&dark) return true;
        if(now<nextSearch) return false;
        nextSearch=now+.5;
        foreach(var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            if(!obj.IsPlayerObject) continue;
            if(obj.OwnerClientId==NetworkManager.ServerClientId) light=obj.transform;
            else dark=obj.transform;
        }
        return light&&dark;
    }
    bool InRoom(Vector3 pos)=>pos.z>55 && Vector3.Distance(pos,patterns.arenaCenter.position)<11;
    public bool CanStart(bool reunited,Vector3 a,Vector3 b)=>reunited&&InRoom(a)&&InRoom(b);
    bool NearCore(Vector3 pos)
    {
        var offset=pos-patterns.arenaCenter.position;
        offset.y=0;
        return offset.sqrMagnitude<=9;
    }
    void Update()
    {
        if(!IsSpawned || !separation.FinalReady) return;
        double now=NetworkManager.ServerTime.Time;
        var s=State;
        if(s.phase==EclipseBossState.Defeated)
        {
            effects.Animate(s,now);
            if(now-s.since>=5) ending.Show();
            return;
        }
        if(!Players(now)) return;
        if(IsServer)
        {
            if(s.phase==EclipseBossState.Idle)
            {
                if(!CanStart(separation.FinalReady,light.position,dark.position)) return;
                s.Begin(EclipseBossState.Introduction,now);
            }
            else
            {
                if(s.ready!=0)
                {
                    if(!NearCore(light.position)) s.restored&=~1;
                    if(!NearCore(dark.position)) s.restored&=~2;
                }
                s.Tick(now,patterns.data,light.position,dark.position);
            }
            if(s.phase!=State.phase || s.epoch!=State.epoch || s.restored!=State.restored) snapshot.Value=s;
        }
        if(s.phase==EclipseBossState.Idle) return;
        effects.Animate(s,now);
        var me=Lane==1?light:dark;
        if(patterns.Draw(s,now,me.position)&&s.Charges(Lane)>0) Send(WardenAction.Hit);
        bool close=NearCore(me.position);
        Rescuing=s.Active && s.Charges(Lane)>0 && s.Charges(3-Lane)==0 &&
            (light.position-dark.position).sqrMagnitude<6.25f;
        int hint=Rescuing?1:s.ready==0?0:!close?2:(s.restored&Lane)==0?3:4;
        if(hint!=prompt){prompt=hint;hud.Hint(hint);}
        hud.Clock(s,now,patterns.data);
        if(!s.Active||Cursor.visible||Keyboard.current==null) return;
        if(Rescuing && Keyboard.current.eKey.wasPressedThisFrame) Send(WardenAction.Revive);
        if(hint==3 && Keyboard.current.qKey.wasPressedThisFrame) Send(WardenAction.Restore);
    }
    public void Send(WardenAction action)=>ActRpc(action,State.epoch);
    [Rpc(SendTo.Server,RequireOwnership=false)]
    void ActRpc(WardenAction action,int epoch,RpcParams rpc=default)
    {
        var s=State;
        if(epoch!=s.epoch||!light||!dark) return;
        int lane=rpc.Receive.SenderClientId==NetworkManager.ServerClientId?1:2;
        if(action==WardenAction.Revive&&(light.position-dark.position).sqrMagnitude>9) return;
        if(action==WardenAction.Restore&&!NearCore((lane==1?light:dark).position)) return;
        s.Apply(lane,action,NetworkManager.ServerTime.Time);
        snapshot.Value=s;
    }
    void Changed(WardenState old,WardenState s)
    {
        if(s.phase!=EclipseBossState.Idle&&!started)
        {
            started=true;
            lightEntranceDoor.enabled=darkEntranceDoor.enabled=false;
            foreach(var line in separation.energyLines) line.enabled=false;
        }
        if(old.epoch!=s.epoch) patterns.Clear();
        hud.Draw(s,Lane);
        if(s.Charges(Lane)<old.Charges(Lane)) hud.Hit();
        effects.React(old,s);
        if(s.phase==EclipseBossState.Defeated&&!won)
        {
            won=true;
            onBossCompleted.Invoke();
        }
    }
}
