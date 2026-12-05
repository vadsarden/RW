using UnityEngine;
using UnityEngine.InputSystem;

// Свободная камера с инерцией: WASD - перемещение, мышь - поворот, Shift - ускорение.
public class TeaserFlyCam : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float boostMultiplier = 3f;
    [SerializeField] private float lookSpeed = 0.15f;
    [SerializeField] private float moveSmoothTime = 0.25f;
    [SerializeField] private float lookSmoothTime = 0.1f;

    private float yaw;
    private float pitch;
    private float yawVel;
    private float pitchVel;
    private float targetYaw;
    private float targetPitch;

    private Vector3 velocity;
    private Vector3 currentMove;

    private void Start()
    {
        yaw = targetYaw = transform.eulerAngles.y;
        pitch = targetPitch = transform.eulerAngles.x;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        if (kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        Vector2 delta = mouse.delta.ReadValue();
        targetYaw += delta.x * lookSpeed;
        targetPitch -= delta.y * lookSpeed;
        targetPitch = Mathf.Clamp(targetPitch, -89f, 89f);

        yaw = Mathf.SmoothDamp(yaw, targetYaw, ref yawVel, lookSmoothTime);
        pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVel, lookSmoothTime);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 input = Vector3.zero;
        if (kb.wKey.isPressed) input += transform.forward;
        if (kb.sKey.isPressed) input -= transform.forward;
        if (kb.aKey.isPressed) input -= transform.right;
        if (kb.dKey.isPressed) input += transform.right;
        if (kb.eKey.isPressed) input += transform.up;
        if (kb.qKey.isPressed) input -= transform.up;

        float speed = kb.leftShiftKey.isPressed ? moveSpeed * boostMultiplier : moveSpeed;
        Vector3 targetMove = input.normalized * speed;

        currentMove = Vector3.SmoothDamp(currentMove, targetMove, ref velocity, moveSmoothTime);
        transform.position += currentMove * Time.deltaTime;
    }
}
