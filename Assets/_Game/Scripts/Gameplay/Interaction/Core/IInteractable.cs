public interface IInteractable
{
    bool CanInteract(InteractionContext context);
    void Interact(InteractionContext context);
    string GetInteractionPrompt(InteractionContext context);
}