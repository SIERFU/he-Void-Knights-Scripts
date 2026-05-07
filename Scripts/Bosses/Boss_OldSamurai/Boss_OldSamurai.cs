using System;
using UnityEngine;
using System.Collections;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public class Boss_OldSamurai : MonoBehaviour
{
    public float MaxHealth = 200f;
    public float MoveSpeed = 2f;
    public float DetectionRadius = 8f;
    public float AttackRange = 1.5f;
    public float AttackCooldown = 1.5f;

    [Header("Teleport Settings")]
    public float TeleportDelay = 2f;
    public float TeleportOffset = 1.5f;
    public float DodgeChance = 0.5f;
    public float AppearDelay = 0.8f;
    public float MaxChaseTime = 5f;

    [Header("Berserk Settings")]
    public float BerserkThreshold = 0.25f;
    public float BerserkSpeedMultiplier = 1.8f;
    public float BerserkCooldownMultiplier = 0.5f;
    public int BerserkAttacksUntilTeleport = 1;
    public float BerserkSlowDuration = 1.5f;
    public float BerserkSlowTimeScale = 0.3f;

    float _currentHealth;
    Transform _player;
    float _lastAttackTime;
    Rigidbody2D _rb;

    bool _isInvisible = false;
    bool _isBerserk = false;
    int _attackCount = 0;
    int _attacksUntilTeleport;
    private float _chaseTimer = 0f;

    // текущие значения с учётом берсерка
    float CurrentSpeed => _isBerserk ? MoveSpeed * BerserkSpeedMultiplier : MoveSpeed;
    float CurrentCooldown => _isBerserk ? AttackCooldown * BerserkCooldownMultiplier : AttackCooldown;

    public event Action<float> OnMove = delegate { };
    public event Action<float> OnDirectionChanged = delegate { };
    public event Action OnAttack = delegate { };
    public event Action OnHit = delegate { };
    public event Action OnVanish = delegate { };
    public event Action OnAppear = delegate { };
    public event Action OnBerserk = delegate { }; // для визуала

    enum State { Idle, Chasing, Attacking, Teleporting, Dead }
    State _state = State.Idle;

    void Start()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.freezeRotation = true;
        _rb.gravityScale = 1f;

        _currentHealth = MaxHealth;
        _attacksUntilTeleport = UnityEngine.Random.Range(2, 4);
        FindPlayer();
    }

    void Update()
    {
        if (_state == State.Dead || _state == State.Teleporting) return;
        if (_player == null) FindPlayer();
        PatrolAndEngage();
    }

    void FindPlayer()
    {
        var go = GameObject.FindWithTag("Player");
        if (go != null) _player = go.transform;
    }

    void PatrolAndEngage()
    {
        if (_player == null)
        {
            _state = State.Idle;
            StopMoving();
            return;
        }

        float dist = Vector2.Distance(transform.position, _player.position);

        if (dist <= AttackRange)
        {
            _state = State.Attacking;
            _chaseTimer = 0f;
            StopMoving();
            TryAttack();
        }
        else if (dist <= DetectionRadius)
        {
            _state = State.Chasing;
            ChasePlayer();

            _chaseTimer += Time.deltaTime;
            if (_chaseTimer >= MaxChaseTime)
            {
                _chaseTimer = 0f;
                _attackCount = 0;
                StartCoroutine(TeleportRoutine());
            }
        }
        else
        {
            _state = State.Idle;
            _chaseTimer = 0f;
            StopMoving();
        }
    }

    void ChasePlayer()
    {
        if (_player == null) return;
        float dir = _player.position.x > transform.position.x ? 1f : -1f;
        _rb.linearVelocity = new Vector2(dir * CurrentSpeed, _rb.linearVelocity.y);
        OnDirectionChanged(dir);
        OnMove(CurrentSpeed);
    }

    void StopMoving()
    {
        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        OnMove(0f);
    }

    void TryAttack()
    {
        if (Time.time - _lastAttackTime < CurrentCooldown) return;
        _lastAttackTime = Time.time;
        _attackCount++;
        OnAttack();

        int threshold = _isBerserk ? BerserkAttacksUntilTeleport : _attacksUntilTeleport;
        if (_attackCount >= threshold)
        {
            _attackCount = 0;
            if (!_isBerserk)
                _attacksUntilTeleport = UnityEngine.Random.Range(2, 4);
            StartCoroutine(TeleportRoutine());
        }
    }

    IEnumerator TeleportRoutine()
    {
        // 1. исчезаем
        _state = State.Teleporting;
        _isInvisible = true;
        StopMoving();
        _rb.simulated = false;
        OnVanish();

        // 2. ждём пока босс невидим
        yield return new WaitForSeconds(TeleportDelay);

        // 3. появляемся за игроком
        if (_player != null)
        {
            float side = UnityEngine.Random.value > 0.5f ? 1f : -1f;
            Vector3 spawnPos = _player.position + new Vector3(side * TeleportOffset, 0f, 0f);
            transform.position = spawnPos;

            float dir = _player.position.x > transform.position.x ? 1f : -1f;
            OnDirectionChanged(dir);
        }

        _rb.simulated = true;
        _isInvisible = false;
        OnAppear();

        // 4. пауза — игрок видит босса но тот ещё не атакует
        yield return new WaitForSeconds(AppearDelay);

        // 5. только теперь начинаем преследование
        _state = State.Chasing;
    }

    void CheckBerserk()
    {
        if (_isBerserk) return;
        if (_currentHealth / MaxHealth <= BerserkThreshold)
        {
            _isBerserk = true;
            _attackCount = 0;
            OnBerserk();
            StartCoroutine(SlowMotionRoutine());
        }
    }

    IEnumerator SlowMotionRoutine()
    {
        Time.timeScale = BerserkSlowTimeScale; // замедляем
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        yield return new WaitForSecondsRealtime(BerserkSlowDuration); // ждём в реальном времени

        Time.timeScale = 1f; // возвращаем нормальную скорость
        Time.fixedDeltaTime = 0.02f;
    }

    public void TakeDamage(float amount)
    {
        if (_state == State.Dead) return;

        if (_isInvisible && UnityEngine.Random.value < DodgeChance)
        {
            Debug.Log("Босс уклонился от урона!");
            return;
        }

        _currentHealth -= amount;
        OnHit();
        CheckBerserk(); // проверяем после каждого урона
        if (_currentHealth <= 0f) Die();
    }

    void Die()
    {
        _state = State.Dead;
        _rb.linearVelocity = Vector2.zero;
        _rb.simulated = false;
        gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, DetectionRadius);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, AttackRange);
    }
}