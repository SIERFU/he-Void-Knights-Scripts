using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemysAI : MonoBehaviour
{
    private MuashroomVisual visual;

    [Header("Movement")]
    public float speed = 2f;

    [Header("Checks")]
    public Transform groundCheck;
    public float checkDistance = 0.5f;
    public Transform edgeCheck;

    [Header("Visuals")]
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public Transform visualRoot;

    [Header("Ground/Wall Settings")]
    public LayerMask groundLayer = ~0;
    public Transform wallCheck;
    public float wallCheckDistance = 0.25f;

    [Header("Flip / Patrol")]
    public float flipCooldown = 0.15f;
    public float turnPause = 0.08f;
    private float lastFlipTime = -10f;

    public bool usePatrolRange = false;
    public float patrolRadius = 2f;
    public float centerWaitTime = 2f;
    public float centerTolerance = 0.05f;

    [Header("Chase Settings")]
    public bool canChase = false;
    public float chaseTriggerRadius = 3f;
    public float chaseMaxDistanceFromStart = 6f;
    public float chaseSpeedMultiplier = 1.5f;
    public float chaseLoseRadius = 5f;

    [Header("Attack Settings")]
    public int attackDamage = 10;
    public float attackRange = 1.0f;
    public float attackCooldown = 1.0f;
    public float attackDuration = 0.5f;
    public float attackKnockbackForce = 3f;

    [Header("Debug")]
    public bool debugRays = false;
    public Color debugEdgeColor = Color.red;
    public Color debugWallColor = Color.green;

    private Rigidbody2D rb;
    private int direction = 1;

    private readonly int isWalkingHash = Animator.StringToHash("IsWalking");
    private readonly int attackHash = Animator.StringToHash("Attack");

    private bool animatorHasParam;
    private bool isWaiting;
    private bool isTurning;
    private bool isAttacking;

    private float startX;
    private bool hasLeftCenter;

    private enum AIState { Patrol, Chase, ReturnToStart }
    private AIState state = AIState.Patrol;

    private Transform playerTransform;

    private Coroutine waitCoroutine;
    private Coroutine turnCoroutine;

    private float lastAttackTime = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.constraints |= RigidbodyConstraints2D.FreezeRotation;

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Start()
    {
        if (groundCheck == null) groundCheck = transform.Find("GroundCheck");
        if (edgeCheck == null) edgeCheck = transform.Find("EdgeCheck");
        if (wallCheck == null) wallCheck = transform.Find("WallCheck");
        if (visualRoot == null && spriteRenderer != null) visualRoot = spriteRenderer.transform;

        startX = transform.position.x;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var p in animator.parameters)
            {
                if (p.name == "IsWalking" && p.type == AnimatorControllerParameterType.Bool)
                {
                    animatorHasParam = true;
                    break;
                }
            }
        }

        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        visual = GetComponentInChildren<MuashroomVisual>();
    }

    void Update()
    {
        UpdateAnimation();
        DetectPlayerAndUpdateState();
    }

    void FixedUpdate()
    {
        switch (state)
        {
            case AIState.Chase:
                if (!isAttacking)
                {
                    MoveTowardsPlayer(speed * chaseSpeedMultiplier);
                    CheckGroundAndWalls(true);
                    TryAttackPlayer();
                }
                else
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
                break;

            case AIState.ReturnToStart:
                if (!isAttacking)
                {
                    MoveTowardsX(startX, speed);
                    CheckGroundAndWalls(false);
                }
                else
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
                break;

            default:
                if (!isWaiting && !isTurning && !isAttacking)
                {
                    rb.linearVelocity = new Vector2(speed * direction, rb.linearVelocity.y);
                    CheckGroundAndWalls(false);
                }
                else
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
                break;
        }

        if (usePatrolRange) PatrolCenterCheck();
    }

    private void CheckGroundAndWalls(bool forChase)
    {
        if (groundCheck == null || edgeCheck == null) return;
        if (isTurning || isWaiting || isAttacking) return;

        // Визуализация лучей для отладки
        if (debugRays)
        {
            Debug.DrawRay(edgeCheck.position, Vector2.down * checkDistance, debugEdgeColor);
            if (wallCheck != null)
                Debug.DrawRay(wallCheck.position, Vector2.right * direction * wallCheckDistance, debugWallColor);
        }

        RaycastHit2D edgeInfo = Physics2D.Raycast(edgeCheck.position, Vector2.down, checkDistance, groundLayer);

        RaycastHit2D wallHit = Physics2D.Raycast(
            wallCheck != null ? wallCheck.position : transform.position,
            Vector2.right * direction,
            wallCheckDistance,
            groundLayer
        );

        bool noEdgeAhead = edgeInfo.collider == null;
        bool hitWall = wallHit.collider != null;

        if (usePatrolRange && !forChase)
        {
            float dx = transform.position.x - startX;
            if (Mathf.Abs(dx) >= patrolRadius && Time.time - lastFlipTime > flipCooldown)
            {
                RequestFlip();
                return;
            }
        }

        if ((noEdgeAhead || hitWall) && Time.time - lastFlipTime > flipCooldown)
        {
            if (forChase)
            {
                state = AIState.ReturnToStart;
            }
            else
            {
                RequestFlip();
            }
        }
    }

    private void RequestFlip()
    {
        if (isTurning) return;
        if (Time.time - lastFlipTime <= flipCooldown) return;

        if (turnCoroutine != null) StopCoroutine(turnCoroutine);
        turnCoroutine = StartCoroutine(DoFlip());
    }

    IEnumerator DoFlip()
    {
        isTurning = true;
        lastFlipTime = Time.time;

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (turnPause > 0f) yield return new WaitForSeconds(turnPause);

        direction = -direction;
        ApplyVisualFlip();

        isTurning = false;
        turnCoroutine = null;
    }

    private void ApplyVisualFlip()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = direction < 0;
            return;
        }

        if (visualRoot != null)
        {
            Vector3 s = visualRoot.localScale;
            s.x = Mathf.Abs(s.x) * (direction < 0 ? -1f : 1f);
            visualRoot.localScale = s;
        }
    }

    private void MoveTowardsPlayer(float runSpeed)
    {
        if (rb == null || playerTransform == null) return;

        float dx = playerTransform.position.x - transform.position.x;
        direction = dx >= 0f ? 1 : -1;

        ApplyVisualFlip();
        rb.linearVelocity = new Vector2(runSpeed * direction, rb.linearVelocity.y);
    }

    private void MoveTowardsX(float targetX, float moveSpeed)
    {
        if (rb == null) return;

        float dx = targetX - transform.position.x;

        if (Mathf.Abs(dx) <= centerTolerance)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        direction = dx >= 0f ? 1 : -1;
        ApplyVisualFlip();

        rb.linearVelocity = new Vector2(moveSpeed * direction, rb.linearVelocity.y);
    }

    private void UpdateAnimation()
    {
        if (animator == null || !animatorHasParam || rb == null) return;

        float hSpeed = Mathf.Abs(rb.linearVelocity.x);
        bool isWalking = !isAttacking && hSpeed > 0.05f;

        animator.SetBool(isWalkingHash, isWalking);
    }

    private void TryAttackPlayer()
    {
        if (playerTransform == null) return;

        float dist = Vector2.Distance(playerTransform.position, transform.position);

        if (dist <= attackRange && Time.time - lastAttackTime >= attackCooldown && !isAttacking)
        {
            StartCoroutine(PerformAttack());
        }
    }

    private IEnumerator PerformAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;

        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

        if (visual != null)
            visual.PlayAttackAnimation();
        else if (animator != null)
            animator.SetTrigger(attackHash);

        if (playerTransform != null)
        {
            var ph = playerTransform.GetComponent<PlayerHealth>();
            if (ph != null)
                ph.TakeDamage(attackDamage, transform.position, attackKnockbackForce);
        }

        yield return new WaitForSeconds(attackDuration);

        isAttacking = false;
    }

    private void PatrolCenterCheck()
    {
        float dx = transform.position.x - startX;

        if (Mathf.Abs(dx) > centerTolerance)
            hasLeftCenter = true;

        if (!isWaiting && hasLeftCenter && Mathf.Abs(dx) <= centerTolerance)
        {
            hasLeftCenter = false;

            if (waitCoroutine != null) StopCoroutine(waitCoroutine);
            waitCoroutine = StartCoroutine(WaitAtCenter(centerWaitTime));
        }
    }

    IEnumerator WaitAtCenter(float time)
    {
        isWaiting = true;

        rb.linearVelocity = Vector2.zero;

        yield return new WaitForSeconds(time);

        direction = (Random.value > 0.5f) ? 1 : -1;
        ApplyVisualFlip();

        isWaiting = false;
    }

    private void DetectPlayerAndUpdateState()
    {
        if (playerTransform == null || !canChase)
        {
            if (state == AIState.Chase)
                state = AIState.ReturnToStart;
            return;
        }

        float distToPlayer = Vector2.Distance(playerTransform.position, transform.position);
        float playerDistFromStart = Mathf.Abs(playerTransform.position.x - startX);
        float selfDistFromStart = Mathf.Abs(transform.position.x - startX);

        switch (state)
        {
            case AIState.Patrol:
                if (distToPlayer <= chaseTriggerRadius && playerDistFromStart <= chaseMaxDistanceFromStart)
                {
                    state = AIState.Chase;
                }
                break;

            case AIState.Chase:
                if (distToPlayer > chaseLoseRadius || selfDistFromStart > chaseMaxDistanceFromStart)
                {
                    state = AIState.ReturnToStart;
                }
                break;

            case AIState.ReturnToStart:
                if (selfDistFromStart <= centerTolerance)
                {
                    state = AIState.Patrol;
                }
                else
                {
                    if (distToPlayer <= chaseTriggerRadius && playerDistFromStart <= chaseMaxDistanceFromStart)
                    {
                        state = AIState.Chase;
                    }
                }
                break;
        }
    }
}