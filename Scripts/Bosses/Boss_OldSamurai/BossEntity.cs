using System;
using UnityEngine;

[RequireComponent(typeof(PolygonCollider2D))]
public class BossEntity : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 200;
    [SerializeField] private int attackDamage = 20;
    [SerializeField] private float attackKnockbackForce = 3f;

    private int currentHealth;
    private bool isDead = false;

    public event Action<int> Damaged;

    private PolygonCollider2D _polyCollider;

    private void Awake()
    {
        _polyCollider = GetComponent<PolygonCollider2D>();

        _polyCollider.isTrigger = true;
        _polyCollider.enabled = false;

        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;

        currentHealth -= amount;

        Damaged?.Invoke(amount);

        if (currentHealth <= 0)
            Die();
    }

    public void PolygonColliderTurnOn()
    {
        _polyCollider.enabled = true;
    }

    public void PolygonColliderTurnOff()
    {
        _polyCollider.enabled = false;
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;

        _polyCollider.enabled = false;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        var boss = GetComponent<Boss_OldSamurai>();
        if (boss != null)
            boss.enabled = false;

        gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        var ph = other.GetComponent<PlayerHealth>();

        if (ph != null)
        {
            ph.TakeDamage(
                attackDamage,
                transform.position,
                attackKnockbackForce
            );
        }
    }
}