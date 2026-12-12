using Unity.Netcode;
using UnityEngine;

public readonly struct InteractionContext
{
    public NetworkObject Interactor { get; }
    public ulong ClientId { get; }
    public CharacterRole CharacterRole { get; }
    public Vector3 InteractionPoint { get; }

    public InteractionContext(NetworkObject interactor, ulong clientId, CharacterRole characterRole, Vector3 interactionPoint)
    {
        Interactor = interactor;
        ClientId = clientId;
        CharacterRole = characterRole;
        InteractionPoint = interactionPoint;
    }
}