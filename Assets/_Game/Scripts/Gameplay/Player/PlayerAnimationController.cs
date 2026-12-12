using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField, Min(0f)] private float directionDamping = 0.1f;

    private PlayerMovement movement;
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");
    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int MovementState = Animator.StringToHash("MovementState");

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (animator != null) animator.applyRootMotion = false;
    }

    private void Update()
    {
        if (animator == null || !movement.IsSpawned || !movement.IsOwner) return;

        Vector2 direction = movement.MoveDirection;
        animator.SetFloat(MoveX, direction.x, directionDamping, Time.deltaTime);
        animator.SetFloat(MoveY, direction.y, directionDamping, Time.deltaTime);
        animator.SetFloat(Speed, movement.MovementSpeed, directionDamping, Time.deltaTime);
        animator.SetInteger(MovementState, (int)movement.MovementState);
    }
}