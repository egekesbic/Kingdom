using UnityEngine;
public class SeparationMechanismInteractable : MonoBehaviour,IInteractable
{
    public SeparationPuzzleController puzzle;
    public int lane;
    public bool crystal;
    protected bool Own(InteractionContext c) => c.Interactor && c.Interactor.IsOwner &&
        c.CharacterRole==(lane==1?CharacterRole.Light:CharacterRole.Dark) && puzzle.Ready;
    public virtual bool CanInteract(InteractionContext c) => Own(c) &&
        (crystal?puzzle.State.crossed==3:(puzzle.State.aligned&lane)==0);
    public virtual string GetInteractionPrompt(InteractionContext c) => !Own(c)?null:
        CanInteract(c)?(crystal?"[E] Synchronize Energy":"[E] Align Temporal Mechanism"):
        crystal?"Both must cross first.":"Aligned. Waiting for your sibling.";
    public virtual void Interact(InteractionContext c)
    {
        if(CanInteract(c)) puzzle.Show(crystal);
    }
}
