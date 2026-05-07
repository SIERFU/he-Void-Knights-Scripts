using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    private InputSystem_Actions inputActions;

    public event EventHandler OnPlayerAttack;
    public event EventHandler OnPlayerDash;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        inputActions = new InputSystem_Actions();
        inputActions.Enable();

        inputActions.Combat.Attack.started += OnAttack;
        inputActions.Player.Dash.performed += OnDash;
    }

    private void OnEnable()
    {
        if (inputActions != null)
            inputActions.Enable();
    }

    private void OnDisable()
    {
        if (inputActions == null) return;

        inputActions.Combat.Attack.started -= OnAttack;
        inputActions.Player.Dash.performed -= OnDash;

        inputActions.Disable();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnAttack(InputAction.CallbackContext ctx)
    {
        OnPlayerAttack?.Invoke(this, EventArgs.Empty);
    }

    private void OnDash(InputAction.CallbackContext ctx)
    {
        OnPlayerDash?.Invoke(this, EventArgs.Empty);
    }

    public Vector2 GetMovementVector()
    {
        return inputActions.Player.Move.ReadValue<Vector2>();
    }

    public bool IsJumpPressed()
    {
        return inputActions.Player.Jump.WasPressedThisFrame();
    }

    public bool IsJumpHeld()
    {
        return inputActions.Player.Jump.ReadValue<float>() > 0.5f;
    }

    public bool IsJumpReleased()
    {
        return inputActions.Player.Jump.WasReleasedThisFrame();
    }
}