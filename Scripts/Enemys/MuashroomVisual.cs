using UnityEngine;

[RequireComponent(typeof(EnemyEntity))] // оставляем только EnemyEntity
public class MuashroomVisual : MonoBehaviour
{
    [SerializeField] private EnemyEntity enemyEntity;
    [SerializeField] private MonoBehaviour enemyAI;

    private Animator _animator;
    private readonly int hitHash = Animator.StringToHash("Hit");
    private readonly int dieHash = Animator.StringToHash("Die");
    private readonly int attackHash = Animator.StringToHash("Attack"); // хэш триггера атаки

    private void Awake()
    {
        // Animator: сначала на этом объекте, затем в дочерних
        _animator = GetComponent<Animator>();
        if (_animator == null) _animator = GetComponentInChildren<Animator>();

        if (enemyEntity == null)
            enemyEntity = GetComponentInParent<EnemyEntity>();

        // Ищем поддерживаемые AI-скрипты без явной ссылки на удалённый EnemyAI
        if (enemyAI == null)
        {
            var ea = GetComponentInParent<EnemysAI>();
            if (ea != null) enemyAI = ea;
            // при необходимости можно добавить другие реализации AI здесь (по имени/интерфейсу),
            // но не использовать прямую ссылку на отсутствующий тип EnemyAI.
        }

        if (enemyEntity != null)
        {
            enemyEntity.Damaged += OnDamaged;
            enemyEntity.Died += OnDied;
        }
        else
        {
            Debug.LogWarning($"{name}: MuashroomVisual: EnemyEntity not assigned/found in parents.");
        }
    }

    private void OnDestroy()
    {
        if (enemyEntity != null)
        {
            enemyEntity.Damaged -= OnDamaged;
            enemyEntity.Died -= OnDied;
        }
    }

    private void OnDamaged(int amount)
    {
        if (_animator != null)
        {
            _animator.SetTrigger(hitHash);
        }
    }

    private void OnDied()
    {
        if (_animator != null)
        {
            _animator.SetTrigger(dieHash);
        }

        if (enemyAI != null) enemyAI.enabled = false;

        var col = GetComponentInParent<Collider2D>();
        if (col != null) col.enabled = false;
    }

    public void FinishDeath()
    {
        if (enemyEntity != null)
            enemyEntity.FinishDeath();
        else
            Destroy(transform.root.gameObject);
    }

    // Эти методы должны вызываться Animation Event в клипе атаки
    public void TriggerAttackAnimationOn()
    {
        if (enemyEntity == null) enemyEntity = GetComponentInParent<EnemyEntity>();
        if (enemyEntity != null)
        {
            enemyEntity.PolygonColliderTurnOn();
            Debug.Log($"{name}: PolygonCollider ON (Attack start)");
        }
    }

    public void TriggerAttackAnimationOff()
    {
        if (enemyEntity == null) enemyEntity = GetComponentInParent<EnemyEntity>();
        if (enemyEntity != null)
        {
            enemyEntity.PolygonColliderTurnOff();
            Debug.Log($"{name}: PolygonCollider OFF (Attack end)");
        }
    }

    // Публичный метод для запуска анимации атаки, вызываемый из AI
    public void PlayAttackAnimation()
    {
        if (_animator == null) _animator = GetComponentInChildren<Animator>();
        if (_animator != null)
            _animator.SetTrigger(attackHash);
        else
            Debug.LogWarning($"{name}: PlayAttackAnimation: Animator not found");
    }
}
