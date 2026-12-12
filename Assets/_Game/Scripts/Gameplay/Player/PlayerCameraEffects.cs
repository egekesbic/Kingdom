using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerCameraEffects : NetworkBehaviour
{
    [Header("General")]
    [Tooltip("Scales all camera effects. Zero restores the original view.")]
    [SerializeField, Range(0f, 1f)] private float globalEffectIntensity = 1f;
    [Header("Head Bob")]
    [SerializeField] private bool enableHeadBob = true;
    [SerializeField, Range(0f, .05f)] private float bobAmplitude = .012f;
    [SerializeField, Range(0f, 15f)] private float bobFrequency = 7f;
    [SerializeField, Range(1f, 20f)] private float bobSmoothing = 8f;
    [Header("Camera Sway")]
    [SerializeField] private bool enableCameraSway = true;
    [SerializeField, Range(0f, 1f)] private float swayIntensity = .025f;
    [SerializeField, Range(0f, 3f)] private float swayLimit = 1f;
    [SerializeField, Range(1f, 30f)] private float swaySmoothing = 10f;
    [Header("Sprint FOV")]
    [SerializeField] private bool enableSprintFov = true;
    [SerializeField, Range(0f, 12f)] private float sprintFovIncrease = 3f;
    [SerializeField, Range(1f, 20f)] private float fovSmoothing = 5f;
    [Header("Jump and Landing")]
    [SerializeField] private bool enableJumpEffect = true;
    [SerializeField] private bool enableLandingEffect = true;
    [SerializeField, Range(0f, .1f)] private float jumpAmplitude = .015f;
    [SerializeField, Range(0f, .1f)] private float landingAmplitude = .025f;
    [SerializeField, Range(1f, 30f)] private float jumpSmoothing = 9f;
    [SerializeField, Range(1f, 30f)] private float landingSmoothing = 12f;
    [Header("Breathing")]
    [SerializeField] private bool enableBreathing = true;
    [SerializeField, Range(0f, .02f)] private float breathingAmplitude = .002f;
    [SerializeField, Range(0f, 5f)] private float breathingFrequency = 1.2f;
    [Header("Movement Inertia")]
    [SerializeField] private bool enableMovementInertia = true;
    [SerializeField, Range(0f, .1f)] private float inertiaAmplitude = .012f;
    [SerializeField, Range(1f, 25f)] private float inertiaSmoothing = 7f;
    [Header("Camera Tilt")]
    [SerializeField] private bool enableCameraTilt = true;
    [SerializeField, Range(0f, 5f)] private float tiltAmplitude = 1f;
    [SerializeField, Range(1f, 25f)] private float tiltSmoothing = 7f;

    private PlayerMovement movement;
    private Camera view;
    private Transform pivot;
    private Vector3 basePosition, offset, inertia;
    private Quaternion baseRotation;
    private float baseFov, phase, breathPhase, swayX, swayY, tilt, jumpOffset, landingOffset, previousVertical;
    private bool wasAirborne, initialized;

    private void Awake() { movement = GetComponent<PlayerMovement>(); }

    private void Initialize()
    {
        view = movement.PlayerCamera;
        if (view == null) return;
        Transform cameraTransform = view.transform;
        Transform parent = cameraTransform.parent;
        var pivotObject = new GameObject("CameraEffectsPivot");
        pivot = pivotObject.transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = cameraTransform.localPosition;
        pivot.localRotation = Quaternion.identity;
        cameraTransform.SetParent(pivot, true);
        basePosition = pivot.localPosition;
        baseRotation = pivot.localRotation;
        baseFov = view.fieldOfView;
        initialized = true;
    }

    private static float Blend(float rate) => 1f - Mathf.Exp(-rate * Time.deltaTime);

    private void LateUpdate()
    {
        if (!IsSpawned || !IsOwner) return;
        if (!initialized) Initialize();
        if (!initialized) return;
        bool active = movement.SpawnReady && !Cursor.visible;
        float weight = active ? globalEffectIntensity : 0f;
        float speed = active ? Mathf.Clamp01(movement.MovementSpeed / Mathf.Max(.01f, movement.SprintSpeed)) : 0f;
        bool airborne = active && (movement.MovementState == PlayerMovementState.Jump || movement.MovementState == PlayerMovementState.Fall);
        if (active && wasAirborne && !airborne && enableLandingEffect)
            landingOffset = -landingAmplitude * Mathf.Clamp01(-previousVertical / 12f);
        wasAirborne = airborne;
        previousVertical = active ? movement.VerticalVelocity : 0f;
        phase += Time.deltaTime * bobFrequency * Mathf.Lerp(.55f, 1.25f, speed);
        breathPhase += Time.deltaTime * breathingFrequency;
        Vector3 bob = enableHeadBob && !airborne ? new Vector3(Mathf.Sin(phase * .5f) * bobAmplitude * .5f, Mathf.Sin(phase) * bobAmplitude, 0f) * speed : Vector3.zero;
        if (enableBreathing) bob.y += Mathf.Sin(breathPhase) * breathingAmplitude * (1f - speed * .7f);
        Vector2 direction = active ? movement.MoveDirection : Vector2.zero;
        Vector3 inertiaTarget = enableMovementInertia ? new Vector3(-direction.x, 0f, -direction.y) * inertiaAmplitude : Vector3.zero;
        inertia = Vector3.Lerp(inertia, inertiaTarget, Blend(inertiaSmoothing));
        float jumpTarget = enableJumpEffect && airborne ? Mathf.Clamp(movement.VerticalVelocity / 10f, -1f, 1f) * jumpAmplitude : 0f;
        jumpOffset = Mathf.Lerp(jumpOffset, jumpTarget, Blend(jumpSmoothing));
        landingOffset = Mathf.Lerp(landingOffset, 0f, Blend(landingSmoothing));
        Vector3 target = (bob + inertia + Vector3.up * (jumpOffset + landingOffset)) * weight;
        offset = Vector3.Lerp(offset, target, Blend(bobSmoothing));
        Vector2 look = active ? movement.LookInput : Vector2.zero;
        swayX = Mathf.Lerp(swayX, enableCameraSway ? Mathf.Clamp(-look.y * swayIntensity, -swayLimit, swayLimit) : 0f, Blend(swaySmoothing));
        swayY = Mathf.Lerp(swayY, enableCameraSway ? Mathf.Clamp(-look.x * swayIntensity, -swayLimit, swayLimit) : 0f, Blend(swaySmoothing));
        tilt = Mathf.Lerp(tilt, enableCameraTilt ? -direction.x * tiltAmplitude : 0f, Blend(tiltSmoothing));
        pivot.localPosition = basePosition + offset;
        pivot.localRotation = baseRotation * Quaternion.Euler(swayX * weight, swayY * weight, tilt * weight);
        float fovTarget = baseFov + (enableSprintFov && movement.MovementState == PlayerMovementState.Run ? sprintFovIncrease * weight : 0f);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, fovTarget, Blend(fovSmoothing));
        if (globalEffectIntensity <= 0f) { pivot.localPosition = basePosition; pivot.localRotation = baseRotation; view.fieldOfView = baseFov; offset = Vector3.zero; }
    }

    public override void OnNetworkDespawn() { Restore(); }
    private void OnDestroy() { Restore(); }
    private void Restore()
    {
        if (!initialized) return;
        if (view != null) { view.fieldOfView = baseFov; view.transform.SetParent(pivot.parent, true); }
        if (pivot != null) Destroy(pivot.gameObject);
        initialized = false;
    }
}
