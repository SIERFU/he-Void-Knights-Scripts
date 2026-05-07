using UnityEngine;

[RequireComponent(typeof(Animator))]
public class OldSamuraiVisual : MonoBehaviour
{
    [SerializeField] private BossEntity bossEntity;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private ParticleSystem berserkParticles;

    private Boss_OldSamurai boss;
    private Animator anim;

    private bool isWalking;
    private bool hasIsWalking;

    private readonly int hitHash = Animator.StringToHash("Hit");
    private readonly int attackHash = Animator.StringToHash("Attack");
    private readonly int isWalkingHash = Animator.StringToHash("isWalking");

    private void Awake()
    {
        anim = GetComponent<Animator>();

        boss = GetComponentInParent<Boss_OldSamurai>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (bossEntity == null)
            bossEntity = GetComponentInParent<BossEntity>();

        if (bossEntity != null)
        {
            bossEntity.Damaged += OnDamaged;
        }
        else
        {
            Debug.LogError("BossEntity НЕ найден!");
        }

        foreach (var p in anim.parameters)
        {
            if (p.name == "isWalking" &&
                p.type == AnimatorControllerParameterType.Bool)
            {
                hasIsWalking = true;
                break;
            }
        }
    }

    private void OnEnable()
    {
        if (boss == null) return;

        boss.OnMove += HandleMove;
        boss.OnAttack += HandleAttack;
        boss.OnHit += HandleHit;
        boss.OnDirectionChanged += HandleDirection;
        boss.OnVanish += HandleVanish;
        boss.OnAppear += HandleAppear;
        boss.OnBerserk += HandleBerserk;
    }

    private void OnDisable()
    {
        if (boss == null) return;

        boss.OnMove -= HandleMove;
        boss.OnAttack -= HandleAttack;
        boss.OnHit -= HandleHit;
        boss.OnDirectionChanged -= HandleDirection;
        boss.OnVanish -= HandleVanish;
        boss.OnAppear -= HandleAppear;
        boss.OnBerserk -= HandleBerserk;
    }

    private void OnDestroy()
    {
        if (bossEntity != null)
            bossEntity.Damaged -= OnDamaged;
    }

    private void Update()
    {
        if (hasIsWalking)
            anim.SetBool(isWalkingHash, isWalking);
    }

    private void HandleMove(float speed)
    {
        isWalking = speed > 0f;
    }

    private void HandleDirection(float dir)
    {
        if (spriteRenderer != null)
            spriteRenderer.flipX = dir < 0f;
    }

    private void HandleAttack()
    {
        anim.SetTrigger(attackHash);
    }

    private void HandleHit()
    {
        anim.SetTrigger(hitHash);
    }

    private void OnDamaged(int amount)
    {
        anim.SetTrigger(hitHash);
    }

    private void HandleVanish()
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        isWalking = false;
    }

    private void HandleAppear()
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
    }

    private void HandleBerserk()
    {
        if (berserkParticles != null)
            berserkParticles.Play();
    }

    // ===== Animation Events =====

    public void TriggerAttackAnimationOn()
    {
        if (bossEntity == null)
        {
            Debug.LogError("BossEntity NULL! Collider ON impossible.");
            return;
        }

        bossEntity.PolygonColliderTurnOn();
    }

    public void TriggerAttackAnimationOff()
    {
        if (bossEntity == null)
        {
            Debug.LogError("BossEntity NULL! Collider OFF impossible.");
            return;
        }

        bossEntity.PolygonColliderTurnOff();
    }
}