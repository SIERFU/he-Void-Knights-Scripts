using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerCharacter : MonoBehaviour
{
    public static PlayerCharacter Instance { get; private set; }

    [Header("Movement")]
    [SerializeField] private float movingInitialSpeed = 3.5f;
    [SerializeField] private float movingMaxSpeed = 6f;
    [SerializeField] private float moveAccelDelay = 0.5f;
    [SerializeField] private float moveAccelDuration = 0.6f;
    [SerializeField] private float minMovingSpeed = 0.1f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 10f;
    [SerializeField] private float doubleJumpForce = 8f;
    [SerializeField] private float maxJumpHoldTime = 0.3f;
    [SerializeField] private float holdGravityMultiplier = 0.55f;

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.7f;
    [SerializeField] private bool allowAirDash = true;
    [SerializeField] private bool disableGravityDuringDash = true;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private PlayerVisual playerVisual;

    private float originalGravity;
    private float currentMoveSpeed;

    private Vector2 input;

    private bool isGrounded;
    private bool facingRight = true;
    private bool isRunning;
    private bool isAttacking;
    private bool isKnocked;

    private bool isDashing;
    private float lastDashTime = -999f;

    private bool jumpRequested;
    private bool doubleJumpRequested;
    private bool canDoubleJump;
    private bool jumpHolding;
    private bool jumpInProgress;
    private float jumpHoldTimer;

    private float moveHoldTimer;

    private Coroutine dashCoroutine;
    private Coroutine knockbackCoroutine;

    private void Awake()
    {
        Instance = this;

        rb = GetComponent<Rigidbody2D>();
        playerVisual = GetComponent<PlayerVisual>();

        currentMoveSpeed = movingInitialSpeed;
        originalGravity = rb.gravityScale;
    }

    private void Start()
    {
        var gi = GameInput.Instance;

        if (gi != null)
        {
            gi.OnPlayerAttack += OnAttack;
            gi.OnPlayerDash += OnDash;
        }

        if (playerVisual == null)
            playerVisual = GetComponentInChildren<PlayerVisual>();
    }

    private void OnDestroy()
    {
        var gi = GameInput.Instance;

        if (gi != null)
        {
            gi.OnPlayerAttack -= OnAttack;
            gi.OnPlayerDash -= OnDash;
        }
    }

    private void Update()
    {
        UpdateGroundCheck();
        HandleInput();
        HandleMovementSpeed();
        HandleFlip();
        HandleJumpInput();
    }

    private void FixedUpdate()
    {
        if (!isKnocked && !isDashing)
        {
            rb.linearVelocity = new Vector2(
                input.x * currentMoveSpeed,
                rb.linearVelocity.y
            );
        }

        HandleJumpPhysics();
    }

    #region Input

    private void HandleInput()
    {
        var gi = GameInput.Instance;

        bool canInput = gi != null && !isAttacking && !isKnocked;

        input = canInput ? gi.GetMovementVector() : Vector2.zero;

        isRunning = Mathf.Abs(input.x) > minMovingSpeed;
    }

    private void OnAttack(object sender, System.EventArgs e)
    {
        StartAttack();
    }

    private void OnDash(object sender, System.EventArgs e)
    {
        TryDash();
    }

    #endregion

    #region Movement

    private void HandleMovementSpeed()
    {
        if (isRunning)
        {
            moveHoldTimer += Time.deltaTime;

            float t = Mathf.Clamp01(
                (moveHoldTimer - moveAccelDelay) / moveAccelDuration
            );

            currentMoveSpeed = Mathf.Lerp(
                movingInitialSpeed,
                movingMaxSpeed,
                t
            );
        }
        else
        {
            moveHoldTimer = 0f;
            currentMoveSpeed = movingInitialSpeed;
        }
    }

    private void HandleFlip()
    {
        if ((input.x > 0 && !facingRight) ||
            (input.x < 0 && facingRight))
        {
            facingRight = !facingRight;

            Vector3 s = transform.localScale;
            s.x *= -1;
            transform.localScale = s;
        }
    }

    #endregion

    #region Ground

    private void UpdateGroundCheck()
    {
        isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer
        );

        if (isGrounded)
        {
            jumpInProgress = false;
            canDoubleJump = false;

            RestoreGravity();
        }
    }

    #endregion

    #region Jump

    private void HandleJumpInput()
    {
        var gi = GameInput.Instance;

        if (gi == null || isAttacking || isKnocked)
            return;

        if (gi.IsJumpPressed())
        {
            if (isGrounded)
            {
                jumpRequested = true;
                jumpHolding = true;
                jumpHoldTimer = 0f;
                canDoubleJump = true;
            }
            else if (canDoubleJump)
            {
                doubleJumpRequested = true;
                canDoubleJump = false;
                jumpHolding = true;
                jumpHoldTimer = 0f;
            }
        }

        if (gi.IsJumpHeld() && jumpInProgress)
        {
            jumpHoldTimer += Time.deltaTime;

            if (jumpHoldTimer > maxJumpHoldTime)
                jumpHolding = false;
        }

        if (gi.IsJumpReleased())
            jumpHolding = false;
    }

    private void HandleJumpPhysics()
    {
        if (jumpRequested)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            jumpRequested = false;
            jumpInProgress = true;
        }

        if (doubleJumpRequested)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                doubleJumpForce
            );

            doubleJumpRequested = false;
            jumpInProgress = true;

            RestoreGravity();
        }

        if (jumpInProgress &&
            jumpHolding &&
            rb.linearVelocity.y > 0)
        {
            rb.gravityScale = originalGravity * holdGravityMultiplier;
        }
        else if (!jumpHolding || rb.linearVelocity.y <= 0)
        {
            RestoreGravity();
        }
    }

    private void RestoreGravity()
    {
        rb.gravityScale = originalGravity;
    }

    #endregion

    #region Dash

    private void TryDash()
    {
        if (!CanDash())
            return;

        if (dashCoroutine != null)
            StopCoroutine(dashCoroutine);

        dashCoroutine = StartCoroutine(DashRoutine());
    }

    private bool CanDash()
    {
        if (isDashing || isKnocked || isAttacking)
            return false;

        if (Time.time - lastDashTime < dashCooldown)
            return false;

        if (!allowAirDash && !isGrounded)
            return false;

        return true;
    }

    private IEnumerator DashRoutine()
    {
        isDashing = true;
        lastDashTime = Time.time;

        float dir =
            Mathf.Abs(input.x) > minMovingSpeed
            ? Mathf.Sign(input.x)
            : (facingRight ? 1 : -1);

        float savedGravity = rb.gravityScale;

        if (disableGravityDuringDash)
            rb.gravityScale = 0f;

        float t = 0f;

        while (t < dashDuration)
        {
            rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);

            t += Time.deltaTime;

            yield return null;
        }

        rb.gravityScale = savedGravity;

        isDashing = false;
        dashCoroutine = null;
    }

    #endregion

    #region Combat

    private void StartAttack()
    {
        if (isAttacking)
            return;

        isAttacking = true;

        playerVisual?.PlayAttackAnimation();
    }

    public void EndAttack()
    {
        isAttacking = false;
    }

    public void ApplyKnockback(Vector2 force, float stun = 0.15f)
    {
        rb.linearVelocity = Vector2.zero;

        rb.AddForce(force, ForceMode2D.Impulse);

        if (knockbackCoroutine != null)
            StopCoroutine(knockbackCoroutine);

        knockbackCoroutine = StartCoroutine(KnockRoutine(stun));
    }

    private IEnumerator KnockRoutine(float t)
    {
        isKnocked = true;

        yield return new WaitForSeconds(t);

        isKnocked = false;
    }

    #endregion

    #region Death

    public void Die()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    #endregion

    #region Public Getters

    public bool IsRunning()
    {
        return isRunning && !isAttacking;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public float GetYVelocity()
    {
        return rb.linearVelocity.y;
    }

    #endregion

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            groundCheck.position,
            groundCheckRadius
        );
    }
}