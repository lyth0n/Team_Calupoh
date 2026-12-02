using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 8f;
    private float horizontalInput;

    [Header("Salto")]
    public float jumpForce = 12f;
    public Transform groundCheck;
    public LayerMask groundLayer;
    private bool isGrounded;

    [Header("Punto de Inicio (Respawn)")]
    [Tooltip("Opcional: asigna un GameObject vacío como punto de inicio. Si queda vacío, usa la posición inicial del jugador.")]
    public Transform startPoint;
    private Vector3 staticStartPosition;

    [Header("Interacción")]
    private GameObject currentInteractable;
    private InteractableObject currentInteractableComponent;

    [Header("Audio")]
    [SerializeField] private AudioSource runLoopSource;
    [SerializeField] private AudioClip runningLoopClip;

    [Header("Animator y Clips")]
    [Tooltip("Opcional: si queda vacío, se busca automáticamente en este GameObject.")]
    [SerializeField] private Animator animator;

    [Tooltip("Controlador base opcional para reemplazar los clips automáticamente con AnimatorOverrideController.")]
    [SerializeField] private RuntimeAnimatorController baseAnimatorController;

    [SerializeField] private AnimationClip idleClip;
    [SerializeField] private AnimationClip runClip;
    [SerializeField] private AnimationClip jumpClip;
    [SerializeField] private AnimationClip interactClip;

    [Tooltip("Si es true, reemplaza los clips del AnimatorOverrideController usando los nombres configurados abajo.")]
    [SerializeField] private bool useOverrideController = true;

    [Header("Nombres de Clips en el Controlador Base (Override)")]
    [SerializeField] private string baseIdleClipName = "Idle";
    [SerializeField] private string baseRunClipName = "Run";
    [SerializeField] private string baseJumpClipName = "Jump";
    [SerializeField] private string baseInteractClipName = "Interact";

    [Header("Parámetros del Animator")]
    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private string isGroundedParam = "IsGrounded";
    [SerializeField] private string verticalVelocityParam = "VerticalVelocity";
    [SerializeField] private string jumpTriggerParam = "Jump";
    [SerializeField] private string interactTriggerParam = "Interact";

    [Tooltip("Invierte el eje X local del jugador cuando se mueve a la izquierda.")]
    [SerializeField] private bool flipScaleWithMovement = true;

    private Rigidbody2D rb;
    private AnimatorOverrideController overrideController;

    private int speedHash;
    private int isGroundedHash;
    private int verticalVelocityHash;
    private int jumpTriggerHash;
    private int interactTriggerHash;

    private HashSet<int> animatorParameters = new HashSet<int>();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        staticStartPosition = startPoint != null ? startPoint.position : transform.position;

        if (runLoopSource != null)
        {
            runLoopSource.playOnAwake = false;
            runLoopSource.loop = true;
            if (runningLoopClip != null)
            {
                runLoopSource.clip = runningLoopClip;
            }
        }

        CacheAnimatorParameters();
        SetupAnimatorOverride();
    }

    void Update()
    {
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, 0.2f, groundLayer);
        }

        UpdateRunLoopAudio();
        UpdateFacing();
        UpdateAnimatorParameters();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
    }

    public void RespawnAtStart()
    {
        Vector3 targetPosition = startPoint != null ? startPoint.position : staticStartPosition;

        transform.position = targetPosition;
        rb.linearVelocity = Vector2.zero;
        horizontalInput = 0f;
        currentInteractable = null;
        currentInteractableComponent = null;

        StopRunLoopAudio();
        SetFacingRight(true);
        ResetTriggerIfExists(jumpTriggerHash);
        ResetTriggerIfExists(interactTriggerHash);
        UpdateAnimatorParameters();
    }

    // --- Callbacks del Input System (Invoke Unity Events) ---

    public void OnMove(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            horizontalInput = 0f;
            StopRunLoopAudio();
            return;
        }

        if (context.valueType == typeof(Vector2))
        {
            horizontalInput = context.ReadValue<Vector2>().x;
        }
        else
        {
            horizontalInput = context.ReadValue<float>();
        }
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isGrounded = false;
            StopRunLoopAudio();
            PlayJumpingSound();
            SetTriggerIfExists(jumpTriggerHash);
        }
    }

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed && currentInteractable != null)
        {
            Interact();
            PlayInteractingSound();
            SetTriggerIfExists(interactTriggerHash);
        }
    }

    // -------------------------------------------------------

    private void CacheAnimatorParameters()
    {
        speedHash = Animator.StringToHash(speedParam);
        isGroundedHash = Animator.StringToHash(isGroundedParam);
        verticalVelocityHash = Animator.StringToHash(verticalVelocityParam);
        jumpTriggerHash = Animator.StringToHash(jumpTriggerParam);
        interactTriggerHash = Animator.StringToHash(interactTriggerParam);

        animatorParameters.Clear();
        if (animator == null) return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            animatorParameters.Add(param.nameHash);
        }
    }

    private void SetupAnimatorOverride()
    {
        if (animator == null || !useOverrideController || baseAnimatorController == null) return;

        overrideController = new AnimatorOverrideController(baseAnimatorController);
        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>(overrideController.overridesCount);
        overrideController.GetOverrides(overrides);

        for (int i = 0; i < overrides.Count; i++)
        {
            AnimationClip originalClip = overrides[i].Key;
            if (originalClip == null) continue;

            if (originalClip.name == baseIdleClipName && idleClip != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, idleClip);
            }
            else if (originalClip.name == baseRunClipName && runClip != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, runClip);
            }
            else if (originalClip.name == baseJumpClipName && jumpClip != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, jumpClip);
            }
            else if (originalClip.name == baseInteractClipName && interactClip != null)
            {
                overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(originalClip, interactClip);
            }
        }

        overrideController.ApplyOverrides(overrides);
        animator.runtimeAnimatorController = overrideController;
    }

    private void UpdateAnimatorParameters()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        if (animatorParameters.Contains(speedHash))
        {
            animator.SetFloat(speedHash, Mathf.Abs(horizontalInput * moveSpeed));
        }

        if (animatorParameters.Contains(isGroundedHash))
        {
            animator.SetBool(isGroundedHash, isGrounded);
        }

        if (animatorParameters.Contains(verticalVelocityHash))
        {
            animator.SetFloat(verticalVelocityHash, rb.linearVelocity.y);
        }
    }

    private void SetTriggerIfExists(int triggerHash)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (animatorParameters.Contains(triggerHash))
        {
            animator.SetTrigger(triggerHash);
        }
    }

    private void ResetTriggerIfExists(int triggerHash)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        if (animatorParameters.Contains(triggerHash))
        {
            animator.ResetTrigger(triggerHash);
        }
    }

    private void UpdateFacing()
    {
        if (!flipScaleWithMovement) return;

        if (horizontalInput > 0.05f)
        {
            SetFacingRight(true);
        }
        else if (horizontalInput < -0.05f)
        {
            SetFacingRight(false);
        }
    }

    private void SetFacingRight(bool facingRight)
    {
        Vector3 scale = transform.localScale;
        float absX = Mathf.Abs(scale.x);
        scale.x = facingRight ? absX : -absX;
        transform.localScale = scale;
    }

    private void UpdateRunLoopAudio()
    {
        if (runLoopSource == null || runLoopSource.clip == null) return;

        bool shouldRunAudioPlay = isGrounded && Mathf.Abs(horizontalInput) > 0.05f;

        if (shouldRunAudioPlay)
        {
            if (!runLoopSource.isPlaying)
            {
                runLoopSource.Play();
            }
        }
        else if (runLoopSource.isPlaying)
        {
            runLoopSource.Stop();
        }
    }

    private void StopRunLoopAudio()
    {
        if (runLoopSource != null && runLoopSource.isPlaying)
        {
            runLoopSource.Stop();
        }
    }

    void Interact()
    {
        if (currentInteractableComponent != null)
        {
            currentInteractableComponent.Interact();
        }
        else if (currentInteractable != null)
        {
            Debug.Log("¡Interactuando con: " + currentInteractable.name + "!");
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable"))
        {
            currentInteractable = collision.gameObject;
            currentInteractableComponent = collision.GetComponent<InteractableObject>();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Interactable") && collision.gameObject == currentInteractable)
        {
            currentInteractable = null;
            currentInteractableComponent = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, 0.2f);
        }

        Gizmos.color = Color.green;
        Vector3 gizmoStart = startPoint != null ? startPoint.position : (Application.isPlaying ? staticStartPosition : transform.position);
        Gizmos.DrawWireSphere(gizmoStart, 0.35f);
    }

    private void PlayJumpingSound()
    {
        if (SFXManager.Instance == null) return;
        SFXManager.Instance.PlayJumpSound();
    }

    private void PlayInteractingSound()
    {
        if (SFXManager.Instance == null) return;
        SFXManager.Instance.PlayInteractSound();
    }
}