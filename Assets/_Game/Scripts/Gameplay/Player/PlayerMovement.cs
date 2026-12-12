using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerMovementState { Idle, Walk, Run, Jump, Fall }

[RequireComponent(typeof(NetworkObject), typeof(CharacterController), typeof(OwnerNetworkTransform))]
[RequireComponent(typeof(PlayerInteraction), typeof(PlayerCameraEffects))]
public class PlayerMovement : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private InputActionAsset inputActions;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float jumpHeight = 1.2f;
    [SerializeField] private float gravity = -20f;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float gamepadLookSpeed = 120f;
    [SerializeField] private float verticalLookLimit = 85f;

    private CharacterController controller;
    private InputActionAsset localActions;
    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private float verticalVelocity;
    private float pitch;
    private bool spawnReady;

    public PlayerMovementState MovementState { get; private set; }
    public Vector2 MoveDirection { get; private set; }
    public float MovementSpeed { get; private set; }
    public float VerticalVelocity => verticalVelocity;
    public float SprintSpeed => sprintSpeed;
    public Camera PlayerCamera => playerCamera;
    public bool SpawnReady => spawnReady;
    public Vector2 LookInput { get; private set; }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!TryGetComponent<PlayerCameraEffects>(out _)) gameObject.AddComponent<PlayerCameraEffects>();

        // CharacterController owns movement and gravity on the player.
        // A dynamic Rigidbody on the same object would also move it in FixedUpdate.
        if (TryGetComponent<Rigidbody>(out var body))
        {
            body.useGravity = false;
            body.isKinematic = true;
        }

        if (playerCamera != null)
            playerCamera.gameObject.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        controller.enabled = false;
        if (!IsOwner) return;



        localActions = Instantiate(inputActions);
        playerMap = localActions.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
        lookAction = playerMap.FindAction("Look", true);
        jumpAction = playerMap.FindAction("Jump", true);
        sprintAction = playerMap.FindAction("Sprint", true);
        playerMap.Enable();
        CursorManager.ShowCursor();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner || !spawnReady || playerMap == null) return;
        if (Cursor.visible) return;

        Vector2 look = lookAction.ReadValue<Vector2>();
        LookInput = look;
        bool isMouse = lookAction.activeControl != null &&
                       lookAction.activeControl.device is Mouse;
        float lookScale = isMouse ? mouseSensitivity : gamepadLookSpeed * Time.deltaTime;
        transform.Rotate(Vector3.up, look.x * lookScale);
        pitch = Mathf.Clamp(pitch - look.y * lookScale, -verticalLookLimit, verticalLookLimit);
        if (playerCamera != null)
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        if (controller.isGrounded && jumpAction.WasPressedThisFrame())
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;

        Vector2 input = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        float speed = sprintAction.IsPressed() ? sprintSpeed : walkSpeed;
        Vector3 movement = (transform.right * input.x + transform.forward * input.y) * speed;
        movement.y = verticalVelocity;
        controller.Move(movement * Time.deltaTime);

        MoveDirection = input;
        MovementSpeed = input.magnitude * speed;
        if (!controller.isGrounded || verticalVelocity > 0f)
            MovementState = verticalVelocity > 0f ? PlayerMovementState.Jump : PlayerMovementState.Fall;
        else if (input.sqrMagnitude < 0.0001f)
            MovementState = PlayerMovementState.Idle;
        else
            MovementState = sprintAction.IsPressed() ? PlayerMovementState.Run : PlayerMovementState.Walk;
    }

    [Rpc(SendTo.Owner)]
    public void CompleteSpawnRpc(Vector3 position, Quaternion rotation)
    {
        if (!IsOwner) return;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        GetComponent<OwnerNetworkTransform>().Teleport(position, rotation, transform.localScale);
        verticalVelocity = 0f;
        controller.enabled = true;
        if (playerCamera != null) playerCamera.gameObject.SetActive(true);
        spawnReady = true;
        CursorManager.HideCursor();
    }
    public override void OnNetworkDespawn()
    {
        spawnReady = false;
        if (IsOwner)
        {
            if (playerMap != null) playerMap.Disable();
            CursorManager.ShowCursor();
        }

        if (playerCamera != null) playerCamera.gameObject.SetActive(false);
        if (localActions != null) Destroy(localActions);
        localActions = null;
        playerMap = null;
    }
}

