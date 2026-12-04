
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-100)]
public class PlayerInputReader : MonoBehaviour
{
    public Vector2 MoveInput { get; private set; }
    public Vector2 LookInput { get; private set; }

    public bool SprintHeld { get; private set; }
    public bool JumpPressed { get; private set; }

    public bool AttackPressed { get; private set; }
    public bool GuardHeld { get; private set; }
    public bool GuardPressed { get; private set; }

    private void Update()
    {
        ReadInput();
    }

    public void ReadInput()
    {
        ResetInput();

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

#if ENABLE_INPUT_SYSTEM

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null)
        {
            float x = 0f;
            float y = 0f;

            if (keyboard.aKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed) x += 1f;
            if (keyboard.wKey.isPressed) y += 1f;
            if (keyboard.sKey.isPressed) y -= 1f;

            MoveInput = new Vector2(x, y);

            SprintHeld =
                keyboard.leftShiftKey.isPressed ||
                keyboard.rightShiftKey.isPressed;

            JumpPressed =
                keyboard.spaceKey.wasPressedThisFrame;
        }

        if (mouse != null)
        {
            LookInput = mouse.delta.ReadValue();

            AttackPressed =
                mouse.leftButton.wasPressedThisFrame;

            GuardHeld =
                mouse.rightButton.isPressed;

            GuardPressed =
                mouse.rightButton.wasPressedThisFrame;
        }

#elif ENABLE_LEGACY_INPUT_MANAGER

        MoveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        LookInput = new Vector2(
            Input.GetAxisRaw("Mouse X"),
            Input.GetAxisRaw("Mouse Y")
        ) * 10f;

        SprintHeld =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        JumpPressed =
            Input.GetKeyDown(KeyCode.Space);

        AttackPressed =
            Input.GetMouseButtonDown(0);

        GuardHeld =
            Input.GetMouseButton(1);

        GuardPressed =
            Input.GetMouseButtonDown(1);

#endif

        MoveInput =
            Vector2.ClampMagnitude(MoveInput, 1f);
    }

    public void ResetInput()
    {
        MoveInput = Vector2.zero;
        LookInput = Vector2.zero;

        SprintHeld = false;
        JumpPressed = false;

        AttackPressed = false;
        GuardHeld = false;
        GuardPressed = false;
    }
}
