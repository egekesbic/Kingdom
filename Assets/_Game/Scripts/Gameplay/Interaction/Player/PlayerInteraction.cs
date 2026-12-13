using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(NetworkObject), typeof(PlayerCharacterRole))]
public class PlayerInteraction : NetworkBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private LayerMask interactionLayers = ~0;
    [SerializeField] private InputActionAsset inputActions;

    public static event Action<PlayerInteraction> LocalPlayerChanged;
    public static PlayerInteraction LocalPlayer { get; private set; }
    public event Action<IInteractable> OnInteractableChanged;
    public event Action<string> OnInteractionPromptChanged;
    public event Action<IInteractable> OnInteractionStarted;
    public event Action<IInteractable> OnInteractionCompleted;
    public event Action<IInteractable> OnInteractionFailed;

    private PlayerCharacterRole role;
    private InputActionAsset actions;
    private InputAction interactAction;
    private IInteractable focused;
    private Component focusedComponent;
    private InteractionContext focusedContext;
    private string prompt;
    private IHoldInteractable holding;

    private void EndHold()
    {
        var old = holding;
        holding = null;
        if (old != null && focusedComponent) old.EndHold(focusedContext);
    }

    private void OnDisable() => ClearFocus();
    private void OnApplicationFocus(bool active) { if (!active) ClearFocus(); }
    public override void OnLostOwnership() => ClearFocus();

    private void Awake()
    {
        role = GetComponent<PlayerCharacterRole>();
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>(true);
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        if (inputActions != null)
        {
            actions = Instantiate(inputActions);
            interactAction = actions.FindAction("Player/Interact", true);
            interactAction.Enable();
        }
        LocalPlayer = this;
        LocalPlayerChanged?.Invoke(this);
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            ClearFocus();
            if (LocalPlayer == this)
            {
                LocalPlayer = null;
                LocalPlayerChanged?.Invoke(null);
            }
        }
        if (actions != null) Destroy(actions);
        actions = null;
        interactAction = null;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;
        if (playerCamera == null || !playerCamera.isActiveAndEnabled || Cursor.visible)
        {
            ClearFocus();
            return;
        }

        IInteractable next = null;
        Component component = null;
        Vector3 point = Vector3.zero;
        if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out RaycastHit hit,
                interactionDistance, interactionLayers, QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
            for (Transform current = hit.collider.transform; current != null; current = current.parent)
            {
                if (current.TryGetComponent<IInteractable>(out next))
                {
                    component = next as Component;
                    break;
                }
            }
        }

        var context = new InteractionContext(NetworkObject, OwnerClientId, role.CurrentRole, point);
        if (!ReferenceEquals(next, focused) || (focusedComponent == null && focused != null))
        {
            ClearFocus();
            focused = next;
            focusedComponent = component;
            focusedContext = context;
            if (focused is IInteractionFocusable focusable) focusable.OnFocusEnter(context);
            OnInteractableChanged?.Invoke(focused);
        }
        else focusedContext = context;

        string currentPrompt = focused == null ? null : focused.GetInteractionPrompt(context);
        if (currentPrompt != prompt)
        {
            prompt = currentPrompt;
            OnInteractionPromptChanged?.Invoke(prompt);
        }

        bool down = interactAction != null ? interactAction.IsPressed() :
            Keyboard.current != null && Keyboard.current.eKey.isPressed;
        if (holding != null && (!down || !holding.CanInteract(context))) EndHold();
        bool pressed = interactAction != null ? interactAction.WasPressedThisFrame() :
            Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        if (!pressed || focused == null) return;
        var target = focused;
        if (!target.CanInteract(context))
        {
            OnInteractionFailed?.Invoke(target);
            return;
        }
        OnInteractionStarted?.Invoke(target);
        try
        {
            if (target is IHoldInteractable hold)
            {
                if (!down || holding != null) return;
                holding = hold;
                hold.BeginHold(context);
            }
            else target.Interact(context);
            OnInteractionCompleted?.Invoke(target);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, focusedComponent);
            OnInteractionFailed?.Invoke(target);
        }
    }

    private void ClearFocus()
    {
        EndHold();
        if (focusedComponent != null && focused is IInteractionFocusable focusable)
            focusable.OnFocusExit(focusedContext);
        bool changed = focused != null;
        focused = null;
        focusedComponent = null;
        if (changed) OnInteractableChanged?.Invoke(null);
        if (prompt != null)
        {
            prompt = null;
            OnInteractionPromptChanged?.Invoke(null);
        }
    }
}
