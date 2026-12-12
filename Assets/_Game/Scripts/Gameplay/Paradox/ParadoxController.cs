using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(NetworkObject))]
public sealed class ParadoxController : NetworkBehaviour
{
    public struct Timeline : INetworkSerializable, IEquatable<Timeline>
    {
        public int Stage, Bits, Anchor, Revision, ResetId;
        public bool CanUndo;
        public int Gates => ParadoxPuzzleData.OpenGates(Bits, Anchor);
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Stage);
            serializer.SerializeValue(ref Bits);
            serializer.SerializeValue(ref Anchor);
            serializer.SerializeValue(ref Revision);
            serializer.SerializeValue(ref ResetId);
            serializer.SerializeValue(ref CanUndo);
        }
        public bool Equals(Timeline other) => Revision == other.Revision;
    }

    [SerializeField] private ParadoxPuzzleData[] stages;
    [SerializeField] private Transform lightCrystal, darkCrystal;
    [SerializeField] private Renderer lightCrystalRenderer, darkCrystalRenderer, eclipseSymbolRenderer;
    [SerializeField] private LineRenderer lightEnergy, darkEnergy;
    [SerializeField] private ParticleSystem completionParticles;
    [SerializeField] private AudioSource completionAudio;
    [SerializeField] private UnityEvent onPuzzleCompleted = new();
    private readonly Stack<int> undo = new();
    private readonly NetworkVariable<Timeline> timeline = new(new Timeline { Anchor = -1 });
    public event Action Changed;
    public Timeline State => timeline.Value;
    public bool Complete => State.Stage >= stages.Length;
    public ParadoxPuzzleData StageData(int index) => stages[index];
    public int StageCount => stages.Length;

    public void Configure(ParadoxPuzzleData[] data) => stages = data;
    public override void OnNetworkSpawn()
    {
        timeline.OnValueChanged += OnTimelineChanged;
        Changed?.Invoke();
        if (Complete) ApplyCompletion();
    }

    public override void OnNetworkDespawn()
    {
        timeline.OnValueChanged -= OnTimelineChanged;
        Changed?.Invoke();
    }

    private void OnTimelineChanged(Timeline previous, Timeline current)
    {
        Changed?.Invoke();
        if (previous.Stage < stages.Length && Complete) ApplyCompletion();
    }

    private void ApplyCompletion()
    {
        ParadoxVisualEffects.Play(lightCrystal, darkCrystal, lightCrystalRenderer, darkCrystalRenderer,
            eclipseSymbolRenderer, lightEnergy, darkEnergy, completionParticles, completionAudio);
        onPuzzleCompleted.Invoke();
    }

    public void SetMechanism(int index, bool active) => SubmitRpc(0, index, active, State.Revision);
    public void SetAnchor(int index) => SubmitRpc(1, index, false, State.Revision);
    public void Undo() => SubmitRpc(2, 0, false, State.Revision);
    public void ResetStage() => SubmitRpc(3, 0, false, State.Revision);
    public void ReachExit() => SubmitRpc(4, 0, false, State.Revision);

    // The host orders puzzle moves. NGO replicates the resulting snapshot, including to late joiners.
    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void SubmitRpc(int action, int index, bool active, int revision, RpcParams rpc = default)
    {
        var next = State;
        if (Complete || revision != next.Revision) return;
        bool light = rpc.Receive.SenderClientId == Unity.Netcode.NetworkManager.ServerClientId;
        switch (action)
        {
            case 0 when light && index >= 0 && index < 3:
                int bits = active ? next.Bits | (1 << index) : next.Bits & ~(1 << index);
                if (bits == next.Bits) return;
                undo.Push(next.Bits);
                next.Bits = bits;
                break;
            case 1 when !light && index >= -1 && index < 6:
                if (index >= 0 && (next.Anchor >= 0 || (next.Gates & (1 << index)) == 0)) return;
                if (next.Anchor == index) return;
                next.Anchor = index;
                break;
            case 2 when light && undo.Count > 0:
                next.Bits = undo.Pop();
                break;
            case 3:
                Reset(ref next);
                break;
            case 4 when !light:
                int gates = stages[next.Stage].RequiredGates;
                if ((next.Gates & gates) != gates) return;
                next.Stage++;
                Reset(ref next);
                break;
            default:
                return;
        }
        next.CanUndo = undo.Count > 0;
        next.Revision++;
        timeline.Value = next;
    }

    private void Reset(ref Timeline state)
    {
        state.Bits = 0;
        state.Anchor = -1;
        state.ResetId++;
        undo.Clear();
    }
}
