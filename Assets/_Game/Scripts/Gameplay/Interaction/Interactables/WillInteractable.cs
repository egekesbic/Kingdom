using UnityEngine;

public sealed class WillInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Sprite willImage;
    [SerializeField] private string willTitle = "Father's Last Will";
    [SerializeField, TextArea(10, 30)] private string willContent;
    public bool CanInteract(InteractionContext context) => UIManager.Instance != null;
    public string GetInteractionPrompt(InteractionContext context) => "[E] Read Father's Will";
    public void Interact(InteractionContext context)
    {
        if (UIManager.Instance != null) UIManager.Instance.ShowWill(willImage, willTitle, willContent);
    }
}
