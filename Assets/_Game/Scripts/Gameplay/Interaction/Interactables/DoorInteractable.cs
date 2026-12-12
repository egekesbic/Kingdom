using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(NetworkObject))]
public class DoorInteractable : NetworkBehaviour, IInteractable
{
    [SerializeField] private Transform doorPivot;
    [SerializeField] private Vector3 openEuler = new Vector3(0, 90, 0);
    [SerializeField] private bool locked;
    [SerializeField] private InteractionAccess access;
    private readonly NetworkVariable<bool> opened = new NetworkVariable<bool>();
    private Quaternion closedRotation;

    private void Awake()
    {
        if (doorPivot == null) doorPivot = transform;
        closedRotation = doorPivot.localRotation;
    }

    public override void OnNetworkSpawn()
    {
        opened.OnValueChanged += OnChanged;
        Apply(opened.Value);
    }

    public override void OnNetworkDespawn() => opened.OnValueChanged -= OnChanged;
    public bool CanInteract(InteractionContext context) => IsSpawned && !locked && InteractionCondition.Allows(access, context.CharacterRole);

    public string GetInteractionPrompt(InteractionContext context)
    {
        if (!InteractionCondition.Allows(access, context.CharacterRole)) return access == InteractionAccess.LightOnly ? "Only Light Can Interact" : "Only Dark Can Interact";
        if (locked) return "Door Locked";
        return opened.Value ? "[E] Close Door" : "[E] Open Door";
    }

    public void Interact(InteractionContext context) => SetDoorStateRpc(!opened.Value);

    [Rpc(SendTo.ClientsAndHost, RequireOwnership = false)]
    private void SetDoorStateRpc(bool value)
    {
        if (IsServer && !locked) opened.Value = value;
    }

    private void OnChanged(bool previous, bool current) => Apply(current);
    private void Apply(bool value) => doorPivot.localRotation = closedRotation * (value ? Quaternion.Euler(openEuler) : Quaternion.identity);
    public void SetLocked(bool value) { if (IsServer) locked = value; }
}