using UnityEngine;
using Unity.Netcode;
using UnityEngine.Events;

public sealed class SeparationPuzzleController : NetworkBehaviour
{
    public ReflectionPuzzleController mirror;
    public TrustSymbol lightDoorSymbol=TrustSymbol.Moon, darkDoorSymbol=TrustSymbol.Eclipse;
    public SeparationMechanismInteractable[] lightMechanisms,darkMechanisms;
    public RoleRestrictedDoor[] lightCorridorDoors,darkCorridorDoors;
    public SeparationHoldInteractable lightHoldMechanism,darkHoldMechanism;
    public SeparationCheckpoint[] lightCheckpoints,darkCheckpoints;
    public SeparationMechanismInteractable lightFinalCrystal,darkFinalCrystal;
    public RoleRestrictedDoor lightFinalDoor,darkFinalDoor;
    public ParticleSystem completionParticles;
    public AudioSource completionAudio;
    public LineRenderer[] energyLines;
    public SeparationVisualEffects effects;
    public BlindPassageUI blind;
    public SharedFrequencyUI frequency;
    public GameObject overlay,completionPanel;
    public UnityEvent onAligned=new(),onPuzzleCompleted=new(),onBothArrived=new();

    readonly NetworkVariable<SeparationPuzzleData> state=new(new SeparationPuzzleData{energy=25});
    public SeparationPuzzleData State=>state.Value;
    public int Lane=>IsHost?1:2;
    public bool Done=>State.complete!=0;
    public bool Ready=>IsSpawned && mirror.IsSpawned && mirror.Done && !Done;
    public bool FinalReady=>State.arrived==3;
    public double Now=>NetworkManager.ServerTime.Time;
    public bool IsUnlocked(RoleRestrictedDoor door)=>door==lightFinalDoor||door==darkFinalDoor?Done:State.aligned==3;
    bool celebrated, reunited;

    public override void OnNetworkSpawn()
    {
        if(IsServer) NetworkManager.OnClientDisconnectCallback+=Disconnected;
        state.OnValueChanged+=Changed;
        mirror.onPuzzleCompleted.AddListener(RefreshClue);
        RefreshClue();
        Changed(default,State);
    }
    void RefreshClue()=>effects.Clue(Ready && State.aligned!=3,Lane, Lane==1?lightDoorSymbol:darkDoorSymbol);
    void Disconnected(ulong id)
    {
        var s=State;
        s.holds=s.panels=0;
        s.ResetBalance();
        state.Value=s;
        Close();
    }
    public override void OnNetworkDespawn()
    {
        state.OnValueChanged-=Changed;
        if(NetworkManager) NetworkManager.OnClientDisconnectCallback-=Disconnected;
        if(mirror) mirror.onPuzzleCompleted.RemoveListener(RefreshClue);
        CancelInvoke();
        Close();
        HideCompletion();
        celebrated=reunited=false;
        foreach(var point in lightCheckpoints) point.ResetPoint();
        foreach(var point in darkCheckpoints) point.ResetPoint();
    }

    public void Show(bool crystal)
    {
        if(!Ready||!UIManager.Instance||!UIManager.Instance.TryOpenExternalPanel(Close)) return;
        effects.startAudio.Play();
        overlay.SetActive(true);
        if(crystal)
        {
            frequency.gameObject.SetActive(true);
            frequency.Draw();
            Send(TrustAction.Enter);
        }
        else blind.Open();
    }
    public void Close()
    {
        if(!overlay || !overlay.activeSelf) return;
        bool leave=frequency.gameObject.activeSelf;
        overlay.SetActive(false);
        blind.gameObject.SetActive(false);
        frequency.gameObject.SetActive(false);
        if(UIManager.Instance) UIManager.Instance.CloseExternalPanel(Close);
        if(leave && IsSpawned && !Done && NetworkManager.IsListening) Send(TrustAction.Leave);
    }

    public void Send(TrustAction action,int value=0)
    {
        if(IsSpawned) SubmitRpc(action,value,State.revision);
    }
    [Rpc(SendTo.Server,RequireOwnership=false)]
    void SubmitRpc(TrustAction action,int value,int version,RpcParams rpc=default)
    {
        if(!mirror.IsSpawned||!mirror.Done) return;
        int lane=rpc.Receive.SenderClientId==NetworkManager.ServerClientId?1:2;
        if(action==TrustAction.Align && value!=(int)(lane==1?darkDoorSymbol:lightDoorSymbol)) return;
        var s=State;
        s.Apply(lane,action,value,version,Now);
        state.Value=s;
    }
    void Update()
    {
        if(!IsSpawned) return;
        var s=State;
        if(IsServer && s.deadline>0 && Now>=s.deadline)
        {
            s.Tick(Now);
            state.Value=s;
        }
        if(s.aligned!=3 || FinalReady) return;
        var owner=PlayerInteraction.LocalPlayer;
        if(!owner) return;
        var points=Lane==1?lightCheckpoints:darkCheckpoints;
        if((s.crossed&Lane)==0 && points[0].Sample(owner.transform.position,s.Open(Lane)))
            Send(TrustAction.Cross);
        if(Done && (s.arrived&Lane)==0 && points[1].Sample(owner.transform.position,true))
            Send(TrustAction.Arrive);
    }
    void Changed(SeparationPuzzleData before,SeparationPuzzleData s)
    {
        var opposite=Lane==1?darkCheckpoints[0]:lightCheckpoints[0];
        opposite.bars.SetActive(!s.Open(3-Lane));
        if((s.aligned&Lane)!=0 && blind.gameObject.activeSelf) Close();
        if(s.aligned==3 && before.aligned!=3) { RefreshClue(); onAligned.Invoke(); }
        effects.Apply(this,before,s);
        if(frequency.gameObject.activeSelf) frequency.Draw();
        if(Done&&!celebrated)
        {
            celebrated=true;
            Close();
            completionPanel.SetActive(true);
            Invoke(nameof(HideCompletion),5);
            completionParticles.Play();
            completionAudio.Play();
            if(mirror.effects.post) mirror.effects.post.PlayPuzzleCompleteEffect();
            onPuzzleCompleted.Invoke();
        }
        if(FinalReady&&!reunited) { reunited=true; onBothArrived.Invoke(); }
    }
    void HideCompletion(){ if(completionPanel) completionPanel.SetActive(false); }
}
