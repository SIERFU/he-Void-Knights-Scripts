using System.Collections;
using UnityEngine;

public class DroppedSword : MonoBehaviour
{
    [Header("Sink settings")]
    public float sinkDelay = 0.25f;
    public float sinkDuration = 1.2f;
    public float sinkSpeed = 2.5f;
    public float destroyAfter = 4f;

    [Header("Attach/physics")]
    public bool detachOnActivate = true;
    public bool useTriggerCollider = true;
    public bool addBoxColliderIfMissing = true;
    public bool applyInitialImpulse = true;
    public Vector2 initialImpulse = new Vector2(0.8f, 1.2f);

    private Rigidbody2D rb;
    private Collider2D col;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.simulated = false;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;
    }

    public void Activate(Vector2? impulse = null)
    {
        if (detachOnActivate)
            transform.SetParent(null, true);

        SetupPhysics(impulse ?? initialImpulse, applyDefaultImpulse: impulse == null);

        StartCoroutine(SinkRoutine());
    }

    public void EnablePhysics(Vector2? impulse = null)
    {
        if (detachOnActivate)
            transform.SetParent(null, true);

        SetupPhysics(impulse ?? initialImpulse, applyDefaultImpulse: !impulse.HasValue);

        StartCoroutine(SinkRoutine());
    }

    public void DisablePhysics()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        if (col != null)
            col.enabled = false;
    }

    private void SetupPhysics(Vector2 impulse, bool applyDefaultImpulse)
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.simulated = true;
        rb.constraints = RigidbodyConstraints2D.None;
        rb.gravityScale = 0f;

        col = GetComponent<Collider2D>();
        if (col == null && addBoxColliderIfMissing)
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            var box = gameObject.AddComponent<BoxCollider2D>();

            if (sr != null && sr.sprite != null)
                box.size = sr.sprite.bounds.size;

            col = box;
        }

        if (col != null)
            col.isTrigger = useTriggerCollider;

        if (applyDefaultImpulse)
            rb.AddForce(impulse, ForceMode2D.Impulse);
    }

    private IEnumerator SinkRoutine()
    {
        yield return new WaitForSecondsRealtime(sinkDelay);

        float t = 0f;

        while (t < sinkDuration)
        {
            if (rb != null)
                rb.linearVelocity = Vector2.down * Mathf.Abs(sinkSpeed);

            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (rb != null)
            rb.linearVelocity = Vector2.zero;

        if (destroyAfter > 0f)
            Destroy(gameObject, destroyAfter);
    }
}