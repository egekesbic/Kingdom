using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(PostProcessingController))]
public sealed class MansionRolePostProcessing : MonoBehaviour
{
    [SerializeField] private Volume qualityVolume;
    [SerializeField] private VolumeProfile lowProfile, mediumProfile, highProfile;
    [SerializeField] private Volume[] roomVolumes;
    [SerializeField, Range(0, 1)] private float roomIntensity = .65f;
    [SerializeField] private bool useProjectQuality = true;
    [SerializeField, Range(0, 2)] private int quality = 1;
    private PostProcessingController effects;
    private Camera ownerCamera;
    private PlayerMovement ownerMovement;
    private int appliedQuality = -1;
    private int cachedQualityIndex = -1, cachedQualitySelection;
    public void Configure(Volume qualityTarget, VolumeProfile low, VolumeProfile medium, VolumeProfile high, Volume[] rooms)
    { qualityVolume = qualityTarget; lowProfile = low; mediumProfile = medium; highProfile = high; roomVolumes = rooms; }
    private void Awake() { effects = GetComponent<PostProcessingController>(); }
    private void OnEnable()
    {
        PlayerInteraction.LocalPlayerChanged += Select;
        RenderPipelineManager.beginCameraRendering += BeginCamera;
        RenderPipelineManager.endCameraRendering += EndCamera;
        Select(PlayerInteraction.LocalPlayer);
    }
    private void OnDisable()
    {
        PlayerInteraction.LocalPlayerChanged -= Select;
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.endCameraRendering -= EndCamera;
        if (effects != null && effects.TargetVolume != null) effects.TargetVolume.weight = 0f;
    }
    private void Select(PlayerInteraction player)
    {
        if (effects == null) effects = GetComponent<PostProcessingController>();
        ownerMovement = player != null ? player.GetComponent<PlayerMovement>() : null;
        ownerCamera = ownerMovement != null ? ownerMovement.PlayerCamera : null;
        if (player == null) effects.SetDefaultProfile();
        else if (player.IsHost) effects.SetLightProfile(); else effects.SetDarkProfile();
        ApplyQuality();
    }
    private void ApplyQuality()
    {
        int selected = quality;
        if (useProjectQuality)
        {
            int index = QualitySettings.GetQualityLevel();
            if (index != cachedQualityIndex)
            {
            cachedQualityIndex = index;
            string name = QualitySettings.names[index];
            cachedQualitySelection = name.IndexOf("mobile", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("low", System.StringComparison.OrdinalIgnoreCase) >= 0 ? 0 :
                name.IndexOf("high", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("pc", System.StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 1;
            }
            selected = cachedQualitySelection;
        }
        if (selected == appliedQuality) return;
        appliedQuality = selected;
        if (qualityVolume != null) qualityVolume.sharedProfile = selected == 0 ? lowProfile : selected == 1 ? mediumProfile : highProfile;
        if (roomVolumes != null) foreach (var room in roomVolumes) if (room != null) room.weight = selected == 0 ? 0f : roomIntensity;
    }
    private void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        ApplyQuality();
        if (ownerCamera == null && ownerMovement != null) ownerCamera = ownerMovement.PlayerCamera;
        if (effects != null && effects.TargetVolume != null) effects.TargetVolume.weight = camera == ownerCamera && ownerCamera != null && ownerCamera.isActiveAndEnabled ? effects.Intensity : 0f;
    }
    private void EndCamera(ScriptableRenderContext context, Camera camera)
    { if (effects != null && effects.TargetVolume != null) effects.TargetVolume.weight = 0f; }
}
