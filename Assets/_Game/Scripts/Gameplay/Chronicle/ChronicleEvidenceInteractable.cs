using UnityEngine;

public sealed class ChronicleEvidenceInteractable : MonoBehaviour,IInteractable
{
    public ChroniclePuzzleController puzzle;
    public ChronicleEvidenceData evidence;
    public Sprite Illustration
    {
        get
        {
            if(evidence.evidenceSprite) return evidence.evidenceSprite;
            foreach(var entry in puzzle.data.evidence)
                if(entry.evidenceId==evidence.evidenceId) return entry.evidenceSprite;
            return null;
        }
    }
    public bool CanInteract(InteractionContext c) => c.Interactor!=null && c.Interactor.IsOwner &&
        puzzle.IsSpawned && c.CharacterRole==evidence.requiredCharacterRole && UIManager.Instance && !UIManager.Instance.IsMenuOpen;
    public string GetInteractionPrompt(InteractionContext c) => c.CharacterRole==evidence.requiredCharacterRole ?
        "[E] Examine Memory" : "Only "+evidence.requiredCharacterRole+" can read this memory.";
    public void Interact(InteractionContext c)
    {
        if(CanInteract(c)) puzzle.ui.Read(this);
    }
}
