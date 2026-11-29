using UnityEngine;

/// <summary>
/// CSC495 Lab 09 - Listing 1.
/// Keyboard-controlled player (WASD / arrows, Left Shift = run) using a CharacterController.
/// Attach to the Player ROOT object (the same object that has the CharacterController).
/// The Mixamo model is a child; its Animator receives the "Speed" float.
/// Requires: Active Input Handling = Both (or Input Manager (Old)).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class IndoorPlayerController : MonoBehaviour
{
    public float walkSpeed = 3f;
    public float runSpeed = 5.5f;
    public float gravity = -18f;
    public float turnSpeed = 12f;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
    }

    private void Update()
    {
        // Read input and build a world-space move direction (top-down style).
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 moveInput = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);

        bool running = Input.GetKey(KeyCode.LeftShift);
        float moveSpeed = running ? runSpeed : walkSpeed;

        // Smoothly rotate toward the travel direction.
        if (moveInput.sqrMagnitude > 0.01f)
        {
            Quaternion facing = Quaternion.LookRotation(moveInput);
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, turnSpeed * Time.deltaTime);
        }

        // Simple gravity so the player stays on the floor.
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveInput * moveSpeed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        // Drive Idle / Walk / Run in the Animator (0 = idle, 0.5 = walk, 1 = run).
        if (animator != null)
        {
            float animationSpeed = moveInput.magnitude * (running ? 1f : 0.5f);
            animator.SetFloat("Speed", animationSpeed);
        }
    }
}
