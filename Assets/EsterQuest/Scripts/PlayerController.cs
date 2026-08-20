using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;

    private PlayerControls playerControls;
    private Rigidbody2D rb;

    private Vector2 movementInput;
    private Vector2 facingDirection = Vector2.down;

    public Vector2 MovementInput => movementInput;
    public Vector2 FacingDirection => facingDirection;

    private void Awake()
    {
        playerControls = new PlayerControls();
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls.Disable();
    }

    private void Update()
    {
        ReadInput();
        UpdateFacingDirection();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void ReadInput()
    {
        movementInput = playerControls.Movement.Move.ReadValue<Vector2>();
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
        rb.MovePosition(rb.position + movementInput * moveSpeed * Time.fixedDeltaTime);
    }
}