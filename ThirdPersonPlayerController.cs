using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonPlayerController : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 350f;
    [FormerlySerializedAs("moveSpeed")]
    [SerializeField] private float runSpeed = 700f;
    [SerializeField, Range(0.02f, 0.5f)] private float lookSensitivity = 0.12f;
    [SerializeField] private float minLookPitch = -80f;
    [SerializeField] private float maxLookPitch = 80f;

    private float lookPitch;
    private bool cursorLocked;

        [SerializeField] private float gravityScale = 60f;
    [SerializeField] private float groundStick = -200f;
    [SerializeField] private Transform movementCamera;
    [SerializeField] private Animator movementAnimator;


    [Header("Animation")]
    [Tooltip("Animator on the visible rigged model. Driven by a 'Speed' float (0=idle, ~0.4=walk, 1=run).")]
    [SerializeField] private Animator animator;
    [Tooltip("Hold Left Shift to run instead of walk.")]
    [SerializeField] private bool leftShiftToRun = true;

    private CharacterController controller;
    private Vector3 verticalVelocity;
    private float animSpeed;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");

private void Awake()
    {
        controller = GetComponent<CharacterController>();
        SnapToGround();
        if (movementCamera == null && Camera.main != null)
            movementCamera = Camera.main.transform;

        Animator activeAnimator = GetComponent<Animator>();
        if (activeAnimator == null || !activeAnimator.enabled || activeAnimator.runtimeAnimatorController == null)
        {
            activeAnimator = null;
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator candidate = animators[i];
                if (candidate == null || !candidate.gameObject.activeInHierarchy || !candidate.enabled || candidate.runtimeAnimatorController == null)
                    continue;
                if (candidate.gameObject.name == "AnimSource" || candidate.transform.root != transform.root)
                    continue;
                activeAnimator = candidate;
                break;
            }
        }

        movementAnimator = activeAnimator;
        animator = activeAnimator;
        if (activeAnimator != null)
        {
            activeAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            activeAnimator.updateMode = AnimatorUpdateMode.Normal;
            activeAnimator.Play("Idle", 0, 0f);
        }

        AlignVisualToGround();
    }

private void Start()
    {
        if (movementCamera == null && Camera.main != null)
            movementCamera = Camera.main.transform;

        if (movementCamera != null)
        {
            lookPitch = movementCamera.localEulerAngles.x;
            if (lookPitch > 180f)
                lookPitch -= 360f;
            lookPitch = Mathf.Clamp(lookPitch, minLookPitch, maxLookPitch);
            movementCamera.localRotation = Quaternion.Euler(lookPitch, 0f, 0f);
        }

        SetCursorLocked(true);
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }


    private void SnapToGround()
    {
        Vector3 probeOrigin = transform.position + Vector3.up * 200f;
        RaycastHit[] hits = Physics.RaycastAll(probeOrigin, Vector3.down, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float closestGroundY = float.NegativeInfinity;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform))
                continue;

            if (hit.point.y > closestGroundY)
                closestGroundY = hit.point.y;
        }

        if (float.IsNegativeInfinity(closestGroundY))
            return;

        float worldScaleY = Mathf.Abs(transform.lossyScale.y);
        float bottomOffset = (controller.center.y - controller.height * 0.5f) * worldScaleY;
        Vector3 position = transform.position;
        position.y = closestGroundY - bottomOffset + controller.skinWidth;
        transform.position = position;
    }

    private void AlignVisualToGround()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        RaycastHit hit;
        if (!Physics.Raycast(transform.position + Vector3.up * 200f, Vector3.down, out hit, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        Transform visualRoot = renderers[0].transform;
        while (visualRoot.parent != null && visualRoot.parent != transform)
            visualRoot = visualRoot.parent;

        visualRoot.position += Vector3.up * (hit.point.y - bounds.min.y);
    }
private void MoveWithCollision(Vector3 displacement)
    {
        if (displacement.sqrMagnitude <= 0.000001f)
            return;

        controller.Move(displacement);
    }




private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (!cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            SetCursorLocked(true);

        if (cursorLocked && mouse != null && movementCamera != null)
        {
            Vector2 lookDelta = mouse.delta.ReadValue();
            transform.Rotate(Vector3.up, lookDelta.x * lookSensitivity, Space.World);
            lookPitch = Mathf.Clamp(lookPitch - lookDelta.y * lookSensitivity, minLookPitch, maxLookPitch);
            movementCamera.localRotation = Quaternion.Euler(lookPitch, 0f, 0f);
        }

        float forwardInput = 0f;
        float strafeInput = 0f;
        if (cursorLocked && keyboard != null)
        {
            if (keyboard.wKey.isPressed) forwardInput += 1f;
            if (keyboard.sKey.isPressed) forwardInput -= 1f;
            if (keyboard.dKey.isPressed) strafeInput += 1f;
            if (keyboard.aKey.isPressed) strafeInput -= 1f;
        }

        bool running = leftShiftToRun && cursorLocked && keyboard != null && keyboard.leftShiftKey.isPressed;
        Vector3 movement = transform.forward * forwardInput + transform.right * strafeInput;
        bool isMoving = movement.sqrMagnitude > 0.001f;
        if (isMoving)
            MoveWithCollision(movement.normalized * ((running ? runSpeed : walkSpeed) * dt));

        controller.Move(Vector3.down * controller.skinWidth);
        if (controller.isGrounded)
            verticalVelocity.y = groundStick;
        else
            verticalVelocity.y += Physics.gravity.y * gravityScale * dt;

        verticalVelocity.y = Mathf.Max(verticalVelocity.y, -4000f);
        MoveWithCollision(verticalVelocity * dt);

        
        float targetAnimationSpeed = !isMoving ? 0f : (running ? 1f : 0.4f);
        animSpeed = Mathf.MoveTowards(animSpeed, targetAnimationSpeed, 4f * dt);

        Animator activeAnimator = movementAnimator != null && movementAnimator.isActiveAndEnabled ? movementAnimator : animator;
        if (activeAnimator != null && activeAnimator.isActiveAndEnabled)
        {
            activeAnimator.SetFloat(SpeedHash, animSpeed);
            string stateName = animSpeed > 0.75f ? "Running" : (animSpeed > 0.1f ? "Walking" : "Idle");
            AnimatorStateInfo state = activeAnimator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != Animator.StringToHash(stateName) && !activeAnimator.IsInTransition(0))
                activeAnimator.CrossFadeInFixedTime(stateName, 0.1f, 0, 0f);
        }
    }
}
