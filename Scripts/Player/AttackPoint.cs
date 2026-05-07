using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Collider2D))]
public class AttackPoint : MonoBehaviour
{
    public int damage = 10;
    public bool oneHitPerEnable = true;
    public LayerMask targetLayer = ~0;
    public int overlapBufferSize = 8;

    private bool hitThisEnable;
    private Collider2D col;

    private ContactFilter2D contactFilter;
    private Collider2D[] overlapResults;
    private Coroutine hitCoroutine;

    private void Awake()
    {
        col = GetComponent<Collider2D>();

        col.isTrigger = true;
        col.enabled = false;

        contactFilter = new ContactFilter2D();
        contactFilter.useTriggers = true;
        contactFilter.useLayerMask = true;
        contactFilter.layerMask = targetLayer;

        overlapResults = new Collider2D[Mathf.Max(1, overlapBufferSize)];
    }

    private void OnEnable()
    {
        hitThisEnable = false;
    }

    private void OnDisable()
    {
        if (col != null)
            col.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (col == null || !col.enabled) return;
        if (oneHitPerEnable && hitThisEnable) return;

        if (((1 << other.gameObject.layer) & targetLayer) == 0) return;

        var boss = other.GetComponentInParent<Boss_OldSamurai>();
        if (boss != null)
        {
            boss.TakeDamage(damage);
            hitThisEnable = true;
            return;
        }

        var enemy = other.GetComponentInParent<EnemyEntity>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            hitThisEnable = true;
            return;
        }

        var damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            damageable.TakeDamage(damage);
            hitThisEnable = true;
        }
    }

    public void TriggerHit(float duration)
    {
        if (col == null) col = GetComponent<Collider2D>();
        if (col == null) return;

        if (hitCoroutine != null)
        {
            StopCoroutine(hitCoroutine);
            hitCoroutine = null;
        }

        hitCoroutine = StartCoroutine(HitRoutine(duration));
    }

    private IEnumerator HitRoutine(float duration)
    {
        hitThisEnable = false;
        col.enabled = true;

        contactFilter.layerMask = targetLayer;

        int count = col.Overlap(contactFilter, overlapResults);

        if (count > 0)
        {
            for (int i = 0; i < count; i++)
            {
                var other = overlapResults[i];
                if (other == null) continue;

                if (((1 << other.gameObject.layer) & targetLayer) == 0)
                    continue;

                var boss = other.GetComponentInParent<Boss_OldSamurai>();
                if (boss != null)
                {
                    boss.TakeDamage(damage);
                    if (oneHitPerEnable)
                    {
                        hitThisEnable = true;
                        break;
                    }
                    continue;
                }

                var enemy = other.GetComponentInParent<EnemyEntity>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    if (oneHitPerEnable)
                    {
                        hitThisEnable = true;
                        break;
                    }
                    continue;
                }
            }
        }

        yield return new WaitForSeconds(duration);

        col.enabled = false;
        hitCoroutine = null;
    }

    public void EnableHitbox()
    {
        TriggerHit(0.2f);
    }

    public void DisableHitbox()
    {
        if (hitCoroutine != null)
        {
            StopCoroutine(hitCoroutine);
            hitCoroutine = null;
        }

        if (col == null) col = GetComponent<Collider2D>();
        if (col == null) return;

        col.enabled = false;
    }
}