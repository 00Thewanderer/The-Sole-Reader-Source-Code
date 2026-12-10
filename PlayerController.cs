using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 700f;
    public float mouseSensitivity = 2f;

    private CharacterController controller;
    private Camera cam;
    private float xRotation = 0f;
    private float yRotation = 0f;
    private Vector3 verticalVelocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>();

        if (cam == null)
            cam = Camera.main;

        if (controller == null || cam == null)
        {
            Debug.LogError("[PlayerController] A CharacterController and Main Camera are required.", this);
            enabled = false;
            return;
        }

        if (cam.transform.parent != transform)
            cam.transform.SetParent(transform, true);

        // Initialise look rotation from the current transform so the player doesn't snap.
        yRotation = transform.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        // Clamp deltaTime so the very first frames after a scene load (which can have a
        // huge deltaTime) don't launch the player thousands of units across the map and
        // off the floor edge at this large (140x) world scale.
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // --- Mouse look ---
        Vector2 mouseDelta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        float mouseX = mouseDelta.x * mouseSensitivity * 0.02f;
        float mouseY = mouseDelta.y * mouseSensitivity * 0.02f;

        yRotation += mouseX;
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -80f, 80f);

        transform.rotation = Quaternion.Euler(0f, yRotation, 0f);
        cam.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // --- WASD movement (new Input System only) ---
        float x = 0f;
        float z = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed) x -= 1f;
            if (Keyboard.current.dKey.isPressed) x += 1f;
            if (Keyboard.current.sKey.isPressed) z -= 1f;
            if (Keyboard.current.wKey.isPressed) z += 1f;
        }

        Vector3 move = transform.right * x + transform.forward * z;
        if (move.sqrMagnitude > 1f) move.Normalize();

        controller.Move(move * moveSpeed * dt);

        // --- Gravity (scaled for the large 140x world) ---
        // Use a strong downward "stick" force while grounded so the tall CharacterController
        // stays firmly pressed onto the floor and never slowly creeps through it while walking.
        const float gravityScale = 60f;   // multiplies standard gravity to suit the world scale
        const float groundStick = -200f;  // constant downward velocity while grounded
        const float maxFallSpeed = -4000f; // cap so it can't tunnel in one frame

        if (controller.isGrounded)
        {
            verticalVelocity.y = groundStick;
        }
        else
        {
            verticalVelocity.y += Physics.gravity.y * gravityScale * dt;
            if (verticalVelocity.y < maxFallSpeed) verticalVelocity.y = maxFallSpeed;
        }

        controller.Move(verticalVelocity * dt);
    }
}
