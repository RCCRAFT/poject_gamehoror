using UnityEngine;
using UnityEngine.InputSystem;

// First-person walker for the Kampung Map scene. WASD to move, Shift to run,
// Space to jump, mouse to look, Esc to release the cursor.
[RequireComponent(typeof(CharacterController))]
public class MapPlayerController : MonoBehaviour
{
    public float walkSpeed = 5.5f;
    public float runSpeed = 11f;
    public float jumpHeight = 1.2f;
    public float gravity = -22f;
    public float lookSensitivity = 0.11f;

    CharacterController controller;
    Transform cam;
    float pitch;
    Vector3 vertical;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>()?.transform;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        bool lockCursor = Cursor.lockState == CursorLockMode.Locked;

        // read grounded before this frame's moves: Move(zero) clears the collision flags
        bool grounded = controller.isGrounded;

        Vector2 move = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) move.y += 1f;
        if (Keyboard.current.sKey.isPressed) move.y -= 1f;
        if (Keyboard.current.dKey.isPressed) move.x += 1f;
        if (Keyboard.current.aKey.isPressed) move.x -= 1f;

        Vector3 dir = transform.right * move.x + transform.forward * move.y;
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        float speed = Keyboard.current.leftShiftKey.isPressed ? runSpeed : walkSpeed;
        controller.Move(dir * speed * Time.deltaTime);

        if (grounded && vertical.y < 0f) vertical.y = -2f;
        if (grounded && Keyboard.current.spaceKey.wasPressedThisFrame)
            vertical.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        vertical.y = Mathf.Max(vertical.y + gravity * Time.deltaTime, -30f);
        controller.Move(vertical * Time.deltaTime);

        if (lockCursor && Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            transform.Rotate(0f, delta.x * lookSensitivity, 0f);
            pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -80f, 80f);
            if (cam != null) cam.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }
    }
}
