using System;
using UnityEngine;

[RequireComponent(typeof(PolygonCollider2D))]
public class EnemyEntity : MonoBehaviour, IDamageable
{
    [SerializeField] private int maxHealth = 30;

    private int currentHealth;
    private bool isDead;

    public event Action<int> Damaged;
    public event Action Died;

    private PolygonCollider2D polyCollider;

    private void Awake()
    {
        polyCollider = GetComponent<PolygonCollider2D>();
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

    private void Die()
    {
        if (isDead) return;

        isDead = true;
        Died?.Invoke();

        if (polyCollider)
            polyCollider.enabled = false;

        var rb = GetComponent<Rigidbody2D>();
        if (rb)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        var ai = GetComponent<EnemysAI>();
        if (ai)
            ai.enabled = false;

        Destroy(gameObject, 0.5f);
    }

    public void FinishDeath()
    {
        Destroy(gameObject);
    }

    public void PolygonColliderTurnOn()
    {
        if (polyCollider)
            polyCollider.enabled = true;
    }

    public void PolygonColliderTurnOff()
    {
        if (polyCollider)
            polyCollider.enabled = false;
    }

    public int CurrentHealth => currentHealth;
    public bool IsDead => isDead;
}