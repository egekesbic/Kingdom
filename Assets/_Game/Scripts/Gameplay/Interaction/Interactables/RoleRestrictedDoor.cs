using System.Collections;
using Unity.Netcode;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RoleRestrictedDoor : MonoBehaviour, IInteractable
{
    public InteractionAccess requiredRole;
    public Transform doorTransform, secondLeaf;
    public BoxCollider blockingCollider;
    [Tooltip("Optional. Hinge animation owns the pose while this component is enabled.")]
    public Animator doorAnimator;
    public Vector3 openRotation = new(0,-79,0);
    public Vector3 closedRotation;
    [Min(.05f)] public float openDuration = 1.1f;
    public bool startLocked = true;
    public NetworkBehaviour requiredPuzzleCompletion;

    PlayerCharacterRole localRole;
    bool openingOrOpen;
    bool animatorWasEnabled;

    void OnEnable()
    {
        if (doorAnimator)
        {
            animatorWasEnabled = doorAnimator.enabled;
            doorAnimator.enabled = false;
        }
        Close();
        PlayerInteraction.LocalPlayerChanged += Bind;
        Bind(PlayerInteraction.LocalPlayer);
    }

    void OnDisable()
    {
        PlayerInteraction.LocalPlayerChanged -= Bind;
        if (localRole) localRole.RoleReady -= Refresh;
        localRole = null;
        Close();
        if (doorAnimator) doorAnimator.enabled = animatorWasEnabled;
    }

    void Bind(PlayerInteraction player)
    {
        if (localRole) localRole.RoleReady -= Refresh;
        localRole = player ? player.GetComponent<PlayerCharacterRole>() : null;
        if (localRole) localRole.RoleReady += Refresh;
        Refresh();
    }

    public void Refresh()
    {
        if (!isActiveAndEnabled) return;
        bool solved = requiredPuzzleCompletion switch
        {
            ResonancePuzzleController p when p && p.IsSpawned => p.Complete,
            ReflectionPuzzleController r when r && r.IsSpawned => r.Done,
            SeparationPuzzleController s when s && s.IsSpawned => s.IsUnlocked(this),
            _ => false
        };
        CharacterRole? role = localRole && localRole.IsSpawned && localRole.IsOwner
            ? localRole.CurrentRole : null;
        if (SetAccess(solved, role)) StartCoroutine(Open());
    }

    bool SetAccess(bool solved, CharacterRole? role)
    {
        bool authorized = requiredRole == InteractionAccess.Everyone ||
            (role.HasValue && InteractionCondition.Allows(requiredRole, role.Value));
        if ((startLocked && !solved) || !authorized)
        {
            if (openingOrOpen) Close();
            return false;
        }
        if (openingOrOpen) return false;
        openingOrOpen = true;
        return true;
    }

    void Close()
    {
        StopAllCoroutines();
        openingOrOpen = false;
        blockingCollider.enabled = true;
        Pose(0);
    }

    void Pose(float fraction)
    {
        float t = Mathf.SmoothStep(0,1,fraction);
        doorTransform.localRotation = Quaternion.Slerp(Quaternion.Euler(closedRotation), Quaternion.Euler(openRotation), t);
        if (secondLeaf)
        {
            var opposite = openRotation;
            opposite.y = -opposite.y;
            secondLeaf.localRotation = Quaternion.Slerp(Quaternion.Euler(closedRotation), Quaternion.Euler(opposite), t);
        }
        blockingCollider.enabled = fraction < 1;
    }

    IEnumerator Open()
    {
        for (float elapsed = 0; elapsed < openDuration; elapsed += Time.deltaTime)
        {
            Pose(elapsed / openDuration);
            yield return null;
        }
        Pose(1);
    }

    public bool CanInteract(InteractionContext context) => false;
    public void Interact(InteractionContext context) => Refresh();

    public string GetInteractionPrompt(InteractionContext context)
    {
        if (!InteractionCondition.Allows(requiredRole,context.CharacterRole))
            return requiredRole == InteractionAccess.LightOnly ? "Only Light Can Pass" : "Only Dark Can Pass";
        return openingOrOpen ? null : "Door Locked";
    }
}
