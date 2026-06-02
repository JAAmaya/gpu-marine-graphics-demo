using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class FreeCameraController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;
    public float fastMultiplier = 3f;
    public float verticalSpeed = 8f;

    [Header("Look")]
    public float mouseSensitivity = 2f;
    public bool cursorLockedOnStart = true;
    public bool lockCursorOnClick = true;

    float yaw;
    float pitch;

    void Start()
    {
        SyncRotationFromTransform();

        if (cursorLockedOnStart)
        {
            SetCursorLocked(true);
        }
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            SetCursorLocked(false);
            return;
        }

        if (lockCursorOnClick && Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            SyncRotationFromTransform();
            SetCursorLocked(true);
        }

        if (Cursor.lockState == CursorLockMode.Locked && mouse != null)
        {
            Vector2 lookDelta = mouse.delta.ReadValue();
            yaw += lookDelta.x * mouseSensitivity * Time.deltaTime;
            pitch -= lookDelta.y * mouseSensitivity * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, -85f, 85f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        Vector2 moveInput = GetMoveInput(keyboard);
        bool fast = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        float speed = moveSpeed * (fast ? fastMultiplier : 1f);
        Vector3 localMove = new Vector3(moveInput.x, 0f, moveInput.y);

        float vertical = GetVerticalInput(keyboard);

        Vector3 movement = transform.TransformDirection(localMove.normalized) * speed;
        movement += Vector3.up * (vertical * verticalSpeed);
        transform.position += movement * Time.deltaTime;
    }

    static Vector2 GetMoveInput(Keyboard keyboard)
    {
        if (keyboard == null)
            return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            input.x -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            input.x += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            input.y -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            input.y += 1f;

        return input;
    }

    static float GetVerticalInput(Keyboard keyboard)
    {
        if (keyboard == null)
            return 0f;

        float input = 0f;
        if (keyboard.eKey.isPressed || keyboard.spaceKey.isPressed)
            input += 1f;
        if (keyboard.qKey.isPressed || keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed)
            input -= 1f;

        return input;
    }

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void SyncRotationFromTransform()
    {
        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = euler.x > 180f ? euler.x - 360f : euler.x;
    }
}
