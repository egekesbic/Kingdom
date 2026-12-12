using UnityEngine;

public sealed class ChroniclePuzzleInteractable : MonoBehaviour,IInteractable
{
    public ChroniclePuzzleController puzzle;
    public bool CanInteract(InteractionContext c) => c.Interactor!=null && c.Interactor.IsOwner &&
        puzzle.IsSpawned && !puzzle.Complete && UIManager.Instance && !UIManager.Instance.IsMenuOpen;
    public string GetInteractionPrompt(InteractionContext c) => puzzle.Complete?"Chronicle restored":"[E] Reconstruct the Chronicle";
    public void Interact(InteractionContext c)
    {
        if(CanInteract(c)) puzzle.ui.Open();
    }
}
