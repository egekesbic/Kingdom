using UnityEngine;

public sealed class ParadoxInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private ParadoxController puzzle;
    [SerializeField] private ParadoxPastUI past;
    [SerializeField] private ParadoxFutureUI future;
    [SerializeField] private CharacterRole requiredRole;

    public void Configure(ParadoxController controller, ParadoxPastUI pastView, ParadoxFutureUI futureView, CharacterRole role)
    {
        puzzle = controller;
        past = pastView;
        future = futureView;
        requiredRole = role;
    }

    public bool CanInteract(InteractionContext context) => puzzle != null && puzzle.IsSpawned &&
        context.Interactor != null && context.Interactor.IsOwner && context.CharacterRole == requiredRole &&
        UIManager.Instance != null && !UIManager.Instance.IsMenuOpen;

    public string GetInteractionPrompt(InteractionContext context)
    {
        if (context.CharacterRole != requiredRole)
            return requiredRole == CharacterRole.Light ? "The Past answers to Light." : "The Future answers to Dark.";
        return requiredRole == CharacterRole.Light ? "[E] Alter the Past" : "[E] Enter the Future";
    }

    public void Interact(InteractionContext context)
    {
        if (!CanInteract(context)) return;
        if (requiredRole == CharacterRole.Light) past.Open();
        else future.Open();
    }
}
