using System;
using SpaceFrontier.Player;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ModulePickupBehaviour : MonoBehaviour
{
    [Header("Параметры module pickup")]
    [SerializeField, Min(0f)] private float magnetDelay = 0.15f;
    [SerializeField, Min(0f)] private float magnetRadius = 3f;
    [SerializeField, Min(0.1f)] private float magnetSpeed = 8.5f;

    private ModuleDataSO moduleData;
    private Transform playerTransform;
    private Action<ModuleDataSO> collectedCallback;
    private float magnetDelayTimer;
    private float activeMagnetRadius;
    private bool collected;

    public void Initialize(ModuleDataSO module, Transform player, Action<ModuleDataSO> onCollected, float pickupRangeBonus = 0f)
    {
        moduleData = module;
        playerTransform = player;
        collectedCallback = onCollected;
        magnetDelayTimer = Mathf.Max(0f, magnetDelay);
        activeMagnetRadius = Mathf.Max(0f, magnetRadius + Mathf.Max(0f, pickupRangeBonus));
        collected = false;
    }

    private void Reset()
    {
        EnsurePhysicsSetup();
    }

    private void Awake()
    {
        EnsurePhysicsSetup();
        activeMagnetRadius = Mathf.Max(0f, magnetRadius);
    }

    private void Update()
    {
        if (collected)
        {
            return;
        }

        if (magnetDelayTimer > 0f)
        {
            magnetDelayTimer = Mathf.Max(0f, magnetDelayTimer - Time.deltaTime);
            return;
        }

        if (playerTransform == null)
        {
            return;
        }

        Vector3 toPlayer = playerTransform.position - transform.position;
        if (toPlayer.sqrMagnitude > activeMagnetRadius * activeMagnetRadius)
        {
            return;
        }

        float step = Mathf.Max(0.1f, magnetSpeed) * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, playerTransform.position, step);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryCollect(collision != null ? collision.collider : null);
    }

    private void TryCollect(Collider2D other)
    {
        if (collected || other == null || moduleData == null)
        {
            return;
        }

        TeamMember team = other.GetComponentInParent<TeamMember>();
        if (team == null || team.Faction != CombatFaction.Player)
        {
            return;
        }

        collected = true;
        collectedCallback?.Invoke(moduleData);
        Destroy(gameObject);
    }

    private void EnsurePhysicsSetup()
    {
        Collider2D collider = GetComponent<Collider2D>();
        if (collider == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.2f;
            collider = circle;
        }

        collider.isTrigger = true;

        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body == null)
        {
            body = gameObject.AddComponent<Rigidbody2D>();
        }

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.simulated = true;
    }
}
