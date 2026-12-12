using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public sealed class ChroniclePuzzleController : NetworkBehaviour
{
    public ChroniclePuzzleData data;
    public ChroniclePuzzleUI ui;
    public ChronicleVisualEffects effects;
    public UnityEvent onPuzzleCompleted=new();
    public UnityEvent onHostCompleted=new();
    // Atomic snapshot: six locations, confirmation flags, result and board revision.
    const ulong Light=1UL<<24, Dark=1UL<<25, Wrong=1UL<<26, Restored=1UL<<27;
    readonly NetworkVariable<ulong> state=new((ulong)ChroniclePuzzleData.Start);
    public int Board => (int)(state.Value&0xffffff);
    public uint Revision => (uint)(state.Value>>32);
    public bool Complete => (state.Value&Restored)!=0;
    public bool Failed => (state.Value&Wrong)!=0;
    public bool Confirmed(bool shadow) => (state.Value&(shadow?Dark:Light))!=0;
    bool played;

    public override void OnNetworkSpawn()
    {
        state.OnValueChanged+=Changed;
        ui.Initialize(this);
        Changed(0,state.Value);
    }
    public override void OnNetworkDespawn()
    {
        state.OnValueChanged-=Changed;
        ui.Shutdown();
    }
    void Changed(ulong before,ulong after)
    {
        ui.Refresh();
        if(!Complete||played) return;
        played=true;
        ui.Restore();
        effects.Play();
        onPuzzleCompleted.Invoke();
        if(IsServer) onHostCompleted.Invoke();
    }
    public void Drop(int id,int target,uint revision) => SubmitRpc(id,target,revision);
    public void ResetBoard() => SubmitRpc(-1,0,Revision);
    public void Confirm()
    {
        if(ui.journal.Ready) SubmitRpc(-2,0,Revision);
    }
    [Rpc(SendTo.Server,RequireOwnership=false)]
    void SubmitRpc(int id,int slot,uint revision,RpcParams rpc=default)
    {
        if(Complete||Revision!=revision) return;
        ulong nextRevision=(ulong)unchecked(revision+1)<<32;
        if(id==-2)
        {
            bool shadow=rpc.Receive.SenderClientId!=NetworkManager.ServerClientId;
            if(Confirmed(shadow)||!ChroniclePuzzleData.Filled(Board)) return;
            ulong next=(state.Value&~Wrong)|(shadow?Dark:Light);
            if((next&(Light|Dark))==(Light|Dark))
                next=data.Matches(Board)?next|Restored:nextRevision|(uint)Board|Wrong;
            state.Value=next;
            return;
        }
        if(id==-1) { state.Value=nextRevision|ChroniclePuzzleData.Start; return; }
        if(id<0||id>=6||slot<0||slot>=12) return;
        int board=ChroniclePuzzleData.Swap(Board,id,slot);
        if(board!=Board) state.Value=nextRevision|(uint)board;
    }
}
