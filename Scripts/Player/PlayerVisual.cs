using System.Collections;
using UnityEngine;

public class PlayerVisual : MonoBehaviour
{
    [SerializeField] private GameObject swordBack;
    [SerializeField] private GameObject attackPoint;

    private Animator animator;
    private PlayerHealth playerHealth;

    private int isRunningHash;
    private int isGroundedHash;
    private int yVelocityHash;
    private int attackHash;
    private int isDashingHash;
    private int dashHash;

    private readonly int hitHash = Animator.StringToHash("Hit");
    private readonly int dieHash = Animator.StringToHash("Die");

    private Coroutine attackCoroutine;
    private Coroutine deathCoroutine;

    private const float DefaultClipLength = 0.5f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        playerHealth = GetComponent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = GetComponentInChildren<PlayerHealth>();

        isRunningHash = Animator.StringToHash("IsRunning");
        isGroundedHash = Animator.StringToHash("IsGrounded");
        yVelocityHash = Animator.StringToHash("YVelocity");
        attackHash = Animator.StringToHash("Attack");
        isDashingHash = Animator.StringToHash("IsDashing");
        dashHash = Animator.StringToHash("Dash");
    }

    private void OnEnable()
    {
        if (playerHealth == null) return;

        playerHealth.Damaged += OnDamaged;
        playerHealth.Died += OnDied;
    }

    private void OnDisable()
    {
        if (playerHealth == null) return;

        playerHealth.Damaged -= OnDamaged;
        playerHealth.Died -= OnDied;
    }

    private void Update()
    {
        var pc = PlayerCharacter.Instance;
        if (!animator || pc == null) return;

        animator.SetBool(isRunningHash, pc.IsRunning());
        animator.SetBool(isGroundedHash, pc.IsGrounded());
        animator.SetFloat(yVelocityHash, pc.GetYVelocity());
    }

    public void HideSword()
    {
        if (swordBack) swordBack.SetActive(false);
    }

    public void ShowSword()
    {
        if (swordBack) swordBack.SetActive(true);
    }

    public void EnableAttack()
    {
        if (!attackPoint) return;
        attackPoint.GetComponent<AttackPoint>()?.EnableHitbox();
    }

    public void DisableAttack()
    {
        if (!attackPoint) return;
        attackPoint.GetComponent<AttackPoint>()?.DisableHitbox();
    }

    public void PlayAttackAnimation()
    {
        if (!animator || attackCoroutine != null) return;

        HideSword();
        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        animator.SetTrigger(attackHash);

        float clipLength = FindAttackClipLength();
        yield return new WaitForSeconds(clipLength);

        OnAttackEnd();
    }

    private float FindAttackClipLength()
    {
        if (!animator.runtimeAnimatorController)
            return DefaultClipLength;

        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip == null) continue;

            string n = clip.name.ToLower();
            if (n.Contains("attack") || n.Contains("atk"))
                return clip.length / Mathf.Max(0.0001f, animator.speed);
        }

        return DefaultClipLength;
    }

    private void OnAttackEnd()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        ShowSword();
        PlayerCharacter.Instance?.EndAttack();
    }

    public void PlayDashStart()
    {
        if (!animator) return;
        animator.SetBool(isDashingHash, true);
        animator.SetTrigger(dashHash);
    }

    public void PlayDashEnd()
    {
        if (!animator) return;
        animator.SetBool(isDashingHash, false);
    }

    private void OnDamaged(int amount)
    {
        if (!animator) return;

        if (AnimatorHasParam("Hit"))
            animator.SetTrigger(hitHash);
        else
            animator.Play("Hit", -1, 0f);
    }

    private void OnDied()
    {
        if (deathCoroutine != null) return;
        deathCoroutine = StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        var pc = PlayerCharacter.Instance;
        if (pc) pc.enabled = false;

        animator.SetTrigger(dieHash);

        float t = FindDeathClipLength();
        yield return new WaitForSecondsRealtime(t);

        Time.timeScale = 0f;
        deathCoroutine = null;
    }

    private float FindDeathClipLength()
    {
        if (!animator.runtimeAnimatorController)
            return DefaultClipLength;

        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip == null) continue;

            string n = clip.name.ToLower();
            if (n.Contains("die") || n.Contains("death"))
                return clip.length / Mathf.Max(0.0001f, animator.speed);
        }

        return DefaultClipLength;
    }

    private bool AnimatorHasParam(string name)
    {
        if (!animator) return false;

        foreach (var p in animator.parameters)
            if (p.name == name) return true;

        return false;
    }

    public void TriggerSwordPhysics()
    {
        if (!swordBack) return;

        var ds = swordBack.GetComponent<DroppedSword>();
        if (!ds) ds = swordBack.AddComponent<DroppedSword>();

        float dir = transform.localScale.x >= 0 ? 1f : -1f;
        ds.Activate(new Vector2(dir, 1.2f));
    }
}