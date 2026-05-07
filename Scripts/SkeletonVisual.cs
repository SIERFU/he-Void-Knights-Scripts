using UnityEngine;

[RequireComponent(typeof(EnemyEntity))]
public class SkeletonVisual : MonoBehaviour
{
    [SerializeField] private EnemyEntity enemyEntity;
    [SerializeField] private MonoBehaviour enemyAI;

    private Animator animator;

    private readonly int hitHash = Animator.StringToHash("Hit");
    private readonly int dieHash = Animator.StringToHash("Die");
    private readonly int attackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        animator = GetComponent<Animator>();
        if (!animator) animator = GetComponentInChildren<Animator>();

        if (!enemyEntity)
            enemyEntity = GetComponentInParent<EnemyEntity>();

        if (!enemyAI)
            enemyAI = GetComponentInParent<EnemysAI>();

        if (enemyEntity != null)
        {
            enemyEntity.Damaged += OnDamaged;
            enemyEntity.Died += OnDied;
        }
    }

    private void OnDestroy()
    {
        if (enemyEntity == null) return;

        enemyEntity.Damaged -= OnDamaged;
        enemyEntity.Died -= OnDied;
    }

    private void OnDamaged(int amount)
    {
        if (animator)
            animator.SetTrigger(hitHash);
    }

    private void OnDied()
    {
        if (animator)
            animator.SetTrigger(dieHash);

        if (enemyAI)
            enemyAI.enabled = false;

        var col = GetComponentInParent<Collider2D>();
        if (col) col.enabled = false;
    }

    public void FinishDeath()
    {
        if (enemyEntity != null)
            enemyEntity.FinishDeath();
        else
            Destroy(transform.root.gameObject);
    }

    public void TriggerAttackAnimationOn()
    {
        enemyEntity?.PolygonColliderTurnOn();
    }

    public void TriggerAttackAnimationOff()
    {
        enemyEntity?.PolygonColliderTurnOff();
    }

    public void PlayAttackAnimation()
    {
        if (animator)
            animator.SetTrigger(attackHash);
    }
}
