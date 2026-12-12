using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class PostProcessingController : MonoBehaviour
{
    [SerializeField] private Volume volume;
    [SerializeField] private VolumeProfile defaultProfile, lightProfile, darkProfile;
    [Header("Intensity")]
    [SerializeField, Range(0, 1)] private float intensity = 1f;
    [SerializeField, Range(0, 1)] private float bondBloom = .03f;
    [SerializeField, Range(0, 1)] private float puzzleBloom = .025f;
    [SerializeField, Range(0, 1)] private float eclipseBloom = .04f;
    [SerializeField, Range(0, 15)] private float effectSaturation = 5f;
    private VolumeProfile runtimeProfile;
    private ColorAdjustments color;
    private Bloom bloom;
    private Color baseColor;
    private float baseSaturation, baseBloom, timer, duration;
    private Color effectColor;
    private float bloomBoost;
    public float Intensity => intensity;
    public Volume TargetVolume => volume;
    public void Initialize(Volume target, VolumeProfile normal, VolumeProfile light, VolumeProfile dark)
    { volume = target; defaultProfile = normal; lightProfile = light; darkProfile = dark; }
    private void Use(VolumeProfile source)
    {
        if (volume == null || source == null) return;
        ResetEffects();
        if (runtimeProfile != null) { volume.profile = null; Destroy(runtimeProfile); runtimeProfile = null; }
        volume.sharedProfile = source;
        runtimeProfile = volume.profile;
        runtimeProfile.TryGet(out color); runtimeProfile.TryGet(out bloom);
        if (color != null) { baseColor = color.colorFilter.value; baseSaturation = color.saturation.value; }
        if (bloom != null) baseBloom = bloom.intensity.value;
    }
    public void SetDefaultProfile() => Use(defaultProfile);
    public void SetLightProfile() => Use(lightProfile != null ? lightProfile : defaultProfile);
    public void SetDarkProfile() => Use(darkProfile != null ? darkProfile : defaultProfile);
    public void SetEffectIntensity(float value) { intensity = Mathf.Clamp01(value); }
    public void PlayBondEffect() => Play(new Color(1f, .93f, 1f), bondBloom, 1.5f);
    public void PlayPuzzleCompleteEffect() => Play(new Color(1f, .96f, .87f), puzzleBloom, 1.5f);
    public void PlayEclipseEffect() => Play(new Color(.96f, .9f, 1f), eclipseBloom, 3f);
    private void Play(Color tint, float brightness, float seconds)
    { ResetEffects(); effectColor = tint; bloomBoost = brightness; duration = seconds; timer = seconds;
        if (color != null) { color.colorFilter.overrideState = true; color.saturation.overrideState = true; }
        if (bloom != null) bloom.intensity.overrideState = true; }
    private void Update()
    {
        if (timer <= 0f) return;
        timer = Mathf.Max(0, timer - Time.deltaTime);
        float amount = Mathf.Sin((1f - timer / duration) * Mathf.PI);
        if (color != null) { color.colorFilter.value = Color.Lerp(baseColor, effectColor, amount); color.saturation.value = baseSaturation + effectSaturation * amount; }
        if (bloom != null) bloom.intensity.value = baseBloom + bloomBoost * amount;
        if (timer <= 0f) ResetEffects();
    }
    public void ResetEffects()
    {
        timer = 0;
        if (color != null) { color.colorFilter.value = baseColor; color.saturation.value = baseSaturation; color.colorFilter.overrideState = false; color.saturation.overrideState = false; }
        if (bloom != null) { bloom.intensity.value = baseBloom; bloom.intensity.overrideState = false; }
    }
    private void OnDestroy() { if (runtimeProfile != null) { if (volume != null) volume.profile = null; Destroy(runtimeProfile); } }
}
