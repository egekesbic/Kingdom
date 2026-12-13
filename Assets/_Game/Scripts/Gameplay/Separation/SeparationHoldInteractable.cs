public sealed class SeparationHoldInteractable : SeparationMechanismInteractable,IHoldInteractable
{
    public override bool CanInteract(InteractionContext c) => Own(c)&&puzzle.State.CanHold(lane);
    public override string GetInteractionPrompt(InteractionContext c) => CanInteract(c)?"[Hold E] Maintain the Bond":null;
    public override void Interact(InteractionContext c) => BeginHold(c);
    public void BeginHold(InteractionContext c) { if(CanInteract(c)) puzzle.Send(TrustAction.Hold); }
    public void EndHold(InteractionContext c) { if(puzzle && puzzle.IsSpawned) puzzle.Send(TrustAction.Release); }
}
