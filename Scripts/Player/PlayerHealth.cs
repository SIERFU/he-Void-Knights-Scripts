using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;

    private int currentHealth;
    private bool isDead;

    public event Action<int> Damaged;
    public event Action Died;

    public bool IsDead => isDead;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, Vector2.zero, 0f);
    }

    public void TakeDamage(int amount, Vector2 sourcePosition, float knockbackForce = 0f)
    {
        if (isDead) return;

        currentHealth -= amount;
        Damaged?.Invoke(amount);

        Debug.Log($"{name} took {amount} dmg — HP {currentHealth}/{maxHealth}");

        if (knockbackForce > 0f)
        {
            var pc = PlayerCharacter.Instance;

            if (pc != null)
            {
                Vector2 dir = ((Vector2)transform.position - sourcePosition).normalized;
                pc.ApplyKnockback(dir * knockbackForce);
            }
        }

        if (currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        if (isDead) return;

        isDead = true;

        Debug.Log($"{name} died");

        Died?.Invoke();
    }

    public void FinishDeath()
    {
        gameObject.SetActive(false);
    }
}