using UnityEngine;
using Unity.Netcode;
using UnityEngine.Events;

public sealed class ReflectionPuzzleController : NetworkBehaviour
{
    public ReflectionPuzzleData[] stages;
    public ReflectionVisualEffects effects;
    public ReflectionPuzzleUI[] views;
    public GameObject completionPanel;
    public UnityEvent onPuzzleCompleted = new();
    public UnityEvent onHostCompleted = new();
    // Low byte: canonical directions. Next byte: stage. High bits reject stale moves after reset.
    readonly NetworkVariable<int> snapshot=new();
    public int Stage => (snapshot.Value>>8)&255;
    public int Bits => snapshot.Value&255;
    public bool Done => Stage>=stages.Length;
    public readonly ReflectionBeamSolver light=new(), dark=new();
    public bool Aligned => light.Connected && dark.Connected;
    bool celebrated;

    public override void OnNetworkSpawn()
    {
        if(IsServer) snapshot.Value=stages[0].initial;
        snapshot.OnValueChanged+=Changed;
        Changed(0,snapshot.Value);
    }

    public override void OnNetworkDespawn()
    {
        snapshot.OnValueChanged-=Changed;
        CancelInvoke();
        foreach(var view in views) view.Close();
        completionPanel.SetActive(false);
        celebrated=false;
    }

    public void Move(int id,int delta) => MoveRpc(id,delta,snapshot.Value>>8);

    [Rpc(SendTo.Server,RequireOwnership=false)]
    void MoveRpc(int id,int delta,int epoch,RpcParams rpc=default)
    {
        if(Done||Aligned||epoch!=(snapshot.Value>>8)) return;
        if(id==-1) { ResetTo(Stage); return; }
        bool shadow=rpc.Receive.SenderClientId!=NetworkManager.ServerClientId;
        if(id<0||id>3||((id&1)==1)!=shadow||(delta!=1&&delta!=-1)) return;
        int next=ReflectionMirrorState.Move(stages[Stage],Bits,id,shadow?-delta:delta);
        snapshot.Value=(snapshot.Value&~255)|next;
    }

    void ResetTo(int index)
    {
        int generation=unchecked((snapshot.Value&~65535)+65536);
        snapshot.Value=generation|(index<<8)|stages[index].initial;
    }

    void Changed(int oldState,int next)
    {
        CancelInvoke(nameof(Advance));
        var data=stages[Mathf.Min(Stage,stages.Length-1)];
        light.Trace(data,Bits,false);
        dark.Trace(data,Bits,true);
        effects.Apply(this,data);
        foreach(var view in views) view.Refresh();
        if(!Done)
        {
            if(IsServer && Aligned) Invoke(nameof(Advance),.85f);
            return;
        }
        if(celebrated) return;
        celebrated=true;
        completionPanel.SetActive(true);
        Invoke(nameof(Finish),4f);
        onPuzzleCompleted.Invoke();
        if(IsServer) onHostCompleted.Invoke();
    }

    void Advance()
    {
        if(!IsSpawned||!IsServer||Done||!Aligned) return;
        if(Stage+1<stages.Length) ResetTo(Stage+1);
        else snapshot.Value+=256;
    }

    void Finish()
    {
        completionPanel.SetActive(false);
        foreach(var view in views) view.Close();
    }
}
