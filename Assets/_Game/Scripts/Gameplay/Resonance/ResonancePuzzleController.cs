using UnityEngine;
using Unity.Netcode;
using UnityEngine.Events;

public sealed class ResonancePuzzleController : NetworkBehaviour
{
    public ResonancePuzzleData data;
    public ResonancePuzzleUI ui;
    public ResonanceVisualEffects effects;
    public RoleRestrictedDoor exitDoor;
    public UnityEvent onPuzzleCompleted=new();
    readonly NetworkVariable<ResonanceRound> round=new();
    readonly ResonanceAttempt[] attempts=new ResonanceAttempt[2];
    public ResonanceRound State=>round.Value;
    public bool Complete=>State.Complete;
    public int Lane=>IsHost?1:2;
    public double Now=>NetworkManager.ServerTime.Time;
    bool opened,celebrated;
    int operation;
    public override void OnNetworkSpawn()
    {
        if(IsServer)
        {
            round.Value=new ResonanceRound{total=data.requiredRounds,seed=Random.Range(0,195)};
            NetworkManager.OnClientDisconnectCallback+=Disconnected;
        }
        round.OnValueChanged+=Changed;
        Changed(default,State);
    }
    public override void OnNetworkDespawn()
    {
        round.OnValueChanged-=Changed;
        if(NetworkManager) NetworkManager.OnClientDisconnectCallback-=Disconnected;
        Dismiss();
        ui.ResetView();
        celebrated=false;
        System.Array.Clear(attempts,0,attempts.Length);
    }
    void Disconnected(ulong client)
    {
        if(client==NetworkManager.ServerClientId)return;
        attempts[1]=default;
        var s=State;s.Ready(2,false,Now,data);round.Value=s;
    }
    public void Open()
    {
        if(opened||Complete||!UIManager.Instance.TryOpenExternalPanel(Close))return;
        opened=true;
        ui.ShowWaiting();
        ReadyRpc(true);
    }
    void Dismiss()
    {
        if(!opened)return;
        opened=false;
        ui.Hide();
        if(UIManager.Instance)UIManager.Instance.CloseExternalPanel(Close);
    }
    public void Close()
    {
        if(!opened)return;
        Dismiss();
        if(IsSpawned&&!Complete)ReadyRpc(false);
    }
    [Rpc(SendTo.Server,RequireOwnership=false)]
    void ReadyRpc(bool active,RpcParams rpc=default)
    {
        int lane=rpc.Receive.SenderClientId==NetworkManager.ServerClientId?1:2;
        var s=State;s.Ready(lane,active,Now,data);round.Value=s;
    }
    public void Strike()
    {
        var s=State;
        double stamp=Now;
        if(!opened||!s.Playing||stamp<s.start||(s.success&Lane)!=0||!ui.Accept(s,stamp))return;
        StrikeRpc(s.id,++operation,stamp);
    }
    [Rpc(SendTo.Server,RequireOwnership=false)]
    void StrikeRpc(int id,int op,double stamp,RpcParams rpc=default)
    {
        int lane=rpc.Receive.SenderClientId==NetworkManager.ServerClientId?1:2;
        var s=State;
        if(!s.Strike(lane,id,op,stamp,Now,data,ref attempts[lane-1]))return;
        round.Value=s;
    }
    void Update()
    {
        if(!IsSpawned||!IsServer)return;
        var s=State;
        if(!s.Final||s.success==0)return;
        s.Expire(Now,data);
        if(s.id!=State.id)round.Value=s;
    }
    void Changed(ResonanceRound old,ResonanceRound s)
    {
        if(s.Complete)
        {
            if(celebrated)return;
            celebrated=true;
            Dismiss();
            ui.Finish();
            effects.Complete();
            onPuzzleCompleted.Invoke();
        }
        else if(opened)ui.Display(s);
    }
}
