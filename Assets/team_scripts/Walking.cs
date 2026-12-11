
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class Walking : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sneakSpeed = 2f;
    private float hazardSlowMultiplier = 1f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Animator animator;
    private bool isSneaking;

    public bool IsSneaking => isSneaking;

    // Footstep audio
    [Header("Footstep Sounds")]
    [SerializeField] private AudioSource footstepSource;
    [SerializeField] private AudioClip walkingSound;
    [SerializeField] private AudioClip sneakingSound;

    [SerializeField] private float walkingInterval = 0.4f;
    [SerializeField] private float sneakingInterval = 0.65f;

    [SerializeField] private float walkingVolume = 0.6f;
    [SerializeField] private float sneakingVolume = 0.2f;

    private Coroutine footstepCoroutine;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        if (PauseController.IsGamePaused || MenuController.IsMenuOpen)
        {
            rb.linearVelocity = Vector2.zero;
            animator.SetBool("isWalking", false);
            StopFootsteps();
            return;
        }

        float currentSpeed = isSneaking ? sneakSpeed : moveSpeed;
        currentSpeed *= hazardSlowMultiplier;

        rb.linearVelocity = moveInput * currentSpeed;

        animator.SetBool("isSneaking", isSneaking);
        animator.SetBool("isWalking", moveInput.sqrMagnitude > 0.01f);

        // Handle footsteps
        if (moveInput.sqrMagnitude > 0.01f)
        {
            if (footstepCoroutine == null)
            {
                footstepCoroutine = StartCoroutine(PlayFootsteps());
            }
        }
        else
        {
            StopFootsteps();
        }
    }

    private IEnumerator PlayFootsteps()
    {
        while (true)
        {
            if (PauseController.IsGamePaused || MenuController.IsMenuOpen)
                break;

            if (isSneaking)
            {
                if (sneakingSound != null)
                {
                    footstepSource.PlayOneShot(sneakingSound, sneakingVolume);
                }

                yield return new WaitForSeconds(sneakingInterval);
            }
            else
            {
                if (walkingSound != null)
                {
                    footstepSource.PlayOneShot(walkingSound, walkingVolume);
                }

                yield return new WaitForSeconds(walkingInterval);
            }
        }

        footstepCoroutine = null;
    }

    private void StopFootsteps()
    {
        if (footstepCoroutine != null)
        {
            StopCoroutine(footstepCoroutine);
            footstepCoroutine = null;
        }
    }

    public void Move(InputAction.CallbackContext context)
    {
        if (PauseController.IsGamePaused || MenuController.IsMenuOpen)
        {
            moveInput = Vector2.zero;
            animator.SetBool("isWalking", false);
            StopFootsteps();
            return;
        }

        if (context.canceled)
        {
            animator.SetBool("isWalking", false);
            animator.SetFloat("LastInputX", moveInput.x);
            animator.SetFloat("LastInputY", moveInput.y);
        }

        moveInput = context.ReadValue<Vector2>();

        animator.SetBool("isWalking", moveInput.sqrMagnitude > 0.01f);

        animator.SetFloat("InputX", moveInput.x);
        animator.SetFloat("InputY", moveInput.y);
    }

    public void Sneak(InputAction.CallbackContext context)
    {
        if (PauseController.IsGamePaused || MenuController.IsMenuOpen) return;

        if (context.performed)
        {
            isSneaking = true;
        }
        else if (context.canceled)
        {
            isSneaking = false;
        }
    }

    public void SetHazardSlow(float multiplier)
    {
        hazardSlowMultiplier = multiplier;
    }
}
