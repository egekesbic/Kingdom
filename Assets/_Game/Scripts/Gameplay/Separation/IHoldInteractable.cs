public interface IHoldInteractable : IInteractable
{
    void BeginHold(InteractionContext context);
    void EndHold(InteractionContext context);
}
