using UnityEngine;
public sealed class EclipseCrystalInteractable : MonoBehaviour,IInteractable
{
    public EclipseBossController boss;
    public int lane;
    public bool CanInteract(InteractionContext c)=>c.Interactor&&c.Interactor.IsOwner&&
        (c.CharacterRole==CharacterRole.Light?1:2)==lane&&boss.IsSpawned&&boss.State.CanUse(lane)&&!boss.Rescuing;
    public string GetInteractionPrompt(InteractionContext c)=>!CanInteract(c)?null:
        boss.State.phase==EclipseBossState.BrokenSeal?(lane==1?"[E] Weaken Shadow Seal":"[E] Weaken Light Seal"):
        boss.State.phase==EclipseBossState.Purification?"[E] Channel Energy (+20)":"[E] Forge the Bond";
    public void Interact(InteractionContext c){if(CanInteract(c)) boss.Send(WardenAction.Crystal);}
}
