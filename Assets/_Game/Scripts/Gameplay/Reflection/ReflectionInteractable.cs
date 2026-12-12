using UnityEngine;

public sealed class ReflectionInteractable : MonoBehaviour,IInteractable
{
    public ReflectionPuzzleUI view;
    bool Matches(InteractionContext c) => (c.CharacterRole==CharacterRole.Dark)==view.shadow;
    public bool CanInteract(InteractionContext c) => c.Interactor!=null && c.Interactor.IsOwner &&
        Matches(c) && view.puzzle.IsSpawned && !view.puzzle.Done && UIManager.Instance && !UIManager.Instance.IsMenuOpen;
    public string GetInteractionPrompt(InteractionContext c)
    {
        if(view.puzzle.Done) return "Reflections aligned";
        if(!Matches(c)) return view.shadow?"Only Dark can control this crystal.":"Only Light can control this crystal.";
        return view.shadow?"[E] Control Shadow Reflections":"[E] Control Light Reflections";
    }
    public void Interact(InteractionContext c) { if(CanInteract(c)) view.Open(); }
}
