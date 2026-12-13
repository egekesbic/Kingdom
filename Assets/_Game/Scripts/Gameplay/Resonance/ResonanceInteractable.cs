using UnityEngine;
public sealed class ResonanceInteractable : MonoBehaviour,IInteractable
{
    public CharacterRole role;
    public ResonancePuzzleController puzzle;
    public bool CanInteract(InteractionContext c)=>c.Interactor&&c.Interactor.IsOwner&&c.CharacterRole==role&&
        puzzle.IsSpawned&&!puzzle.Complete&&UIManager.Instance&&!UIManager.Instance.IsMenuOpen;
    public string GetInteractionPrompt(InteractionContext c)=>CanInteract(c)?"[E] Activate Resonance":null;
    public void Interact(InteractionContext c){if(CanInteract(c))puzzle.Open();}
}
