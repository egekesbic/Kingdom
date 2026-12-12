using Unity.Netcode;
using UnityEngine;

public enum CharacterRole : byte
{
    Light,
    Dark
}

[RequireComponent(typeof(NetworkObject))]
public class PlayerCharacterRole : NetworkBehaviour
{
    [SerializeField] private SkinnedMeshRenderer lightMesh;
    [SerializeField] private SkinnedMeshRenderer darkMesh;

    private readonly NetworkVariable<CharacterRole> role = new NetworkVariable<CharacterRole>(
        CharacterRole.Dark, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public CharacterRole CurrentRole => role.Value;
    public event System.Action RoleReady;

    public override void OnNetworkSpawn()
    {
        role.OnValueChanged += OnRoleChanged;

        if (IsServer)
        {
            role.Value = OwnerClientId == NetworkManager.ServerClientId
                ? CharacterRole.Light
                : CharacterRole.Dark;
            ApplyRoleRpc(role.Value);
        }

        ApplyRole(role.Value);
        RoleReady?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        role.OnValueChanged -= OnRoleChanged;
    }

    private void OnRoleChanged(CharacterRole previous, CharacterRole current)
    {
        ApplyRole(current);
        RoleReady?.Invoke();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ApplyRoleRpc(CharacterRole value)
    {
        ApplyRole(value);
    }

    private void ApplyRole(CharacterRole value)
    {
        if (lightMesh != null) lightMesh.enabled = value == CharacterRole.Light;
        if (darkMesh != null) darkMesh.enabled = value == CharacterRole.Dark;
    }
}
