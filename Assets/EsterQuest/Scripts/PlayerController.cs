using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;

    private PlayerControls playerControls;
    private Rigidbody2D rb;

    private Vector2 movementInput;
    private Vector2 facingDirection = Vector2.down;
    private bool waitForNeutralInput;
    private readonly HashSet<UnityEngine.Object> movementLockOwners = new();

    public Vector2 MovementInput => movementInput;
    public Vector2 FacingDirection => facingDirection;
    public bool IsMovementLocked
    {
        get
        {
            movementLockOwners.RemoveWhere(owner => owner == null);
            return movementLockOwners.Count > 0;
        }
    }

    public void SetMovementLocked(UnityEngine.Object owner, bool locked)
    {
        if (owner == null) return;
        bool wasLocked = IsMovementLocked;
        if (locked) movementLockOwners.Add(owner);
        else movementLockOwners.Remove(owner);
        if (!wasLocked && IsMovementLocked)
        {
            movementInput = Vector2.zero;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            GetComponent<PushController>()?.StopPushing();
        }
        else if (wasLocked && !IsMovementLocked)
        {
            waitForNeutralInput = true;
        }
    }

    private void Awake()
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        playerControls ??= new PlayerControls();
        playerControls.Enable();
    }

    private void OnDisable()
    {
        movementInput = Vector2.zero;
        waitForNeutralInput = true;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
        playerControls?.Disable();
    }

    private void Update()
    {
        if (IsMovementLocked)
        {
            movementInput = Vector2.zero;
            return;
        }
        ReadInput();
        UpdateFacingDirection();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void ReadInput()
    {
        Vector2 input = playerControls.Movement.Move.ReadValue<Vector2>();
        if (waitForNeutralInput)
        {
            movementInput = Vector2.zero;
            if (input == Vector2.zero)
                waitForNeutralInput = false;
            return;
        }

        movementInput = input;
    }

    private void UpdateFacingDirection()
    {
        if (movementInput != Vector2.zero)
        {
            facingDirection = movementInput.normalized;
        }
    }

    private void Move()
    {
        if (rb == null)
            return;

        if (IsMovementLocked || movementInput == Vector2.zero)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.MovePosition(rb.position + movementInput * moveSpeed * Time.fixedDeltaTime);
    }
}
