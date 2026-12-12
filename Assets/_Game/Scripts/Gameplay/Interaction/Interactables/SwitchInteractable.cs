using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(NetworkObject))]
public class SwitchInteractable : NetworkBehaviour, IInteractable
{
    [SerializeField] private bool singleUse;
    [SerializeField] private InteractionAccess access;
    [SerializeField] private UnityEvent onActivated;
    [SerializeField] private UnityEvent onDeactivated;
    private readonly NetworkVariable<bool> active = new NetworkVariable<bool>();

    public override void OnNetworkSpawn()
    {
        active.OnValueChanged += OnChanged;
        if (active.Value) onActivated?.Invoke();
    }

    public override void OnNetworkDespawn() => active.OnValueChanged -= OnChanged;
    public bool CanInteract(InteractionContext context) => IsSpawned && (!singleUse || !active.Value) && InteractionCondition.Allows(access, context.CharacterRole);

    public string GetInteractionPrompt(InteractionContext context)
    {
        if (!InteractionCondition.Allows(access, context.CharacterRole)) return access == InteractionAccess.LightOnly ? "Only Light Can Interact" : "Only Dark Can Interact";
        return singleUse && active.Value ? "Already activated" : "[E] Activate";
    }

    public void Interact(InteractionContext context) => SetStateRpc(singleUse || !active.Value);

    [Rpc(SendTo.ClientsAndHost, RequireOwnership = false)]
    private void SetStateRpc(bool value)
    {
        if (IsServer && (!singleUse || !active.Value)) active.Value = value;
    }

    private void OnChanged(bool previous, bool current)
    {
        if (current) onActivated?.Invoke();
        else onDeactivated?.Invoke();
    }
}