using UnityEngine;

public class DebugInteractable : MonoBehaviour, IInteractable, IInteractionFocusable
{
    [SerializeField] private InteractionAccess access;
    public bool CanInteract(InteractionContext context) => InteractionCondition.Allows(access, context.CharacterRole);
    public string GetInteractionPrompt(InteractionContext context)
    {
        if (!CanInteract(context)) return access == InteractionAccess.LightOnly ? "Only Light Can Interact" : "Only Dark Can Interact";
        return "[E] Interact";
    }
    public void Interact(InteractionContext context) => Debug.Log($"Interaction by {context.ClientId} ({context.CharacterRole})", this);
    public void OnFocusEnter(InteractionContext context) { }
    public void OnFocusExit(InteractionContext context) { }
}