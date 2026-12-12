using UnityEngine;

public class LetterInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string title;
    [SerializeField, TextArea(3, 12)] private string content;
    [SerializeField] private InteractionAccess access;

    public bool CanInteract(InteractionContext context) => InteractionCondition.Allows(access, context.CharacterRole) && UIManager.Instance != null;
    public string GetInteractionPrompt(InteractionContext context)
    {
        if (!InteractionCondition.Allows(access, context.CharacterRole)) return access == InteractionAccess.LightOnly ? "Only Light Can Interact" : "Only Dark Can Interact";
        return "[E] Read Letter";
    }
    public void Interact(InteractionContext context) => UIManager.Instance.ShowLetter(title, content);
}