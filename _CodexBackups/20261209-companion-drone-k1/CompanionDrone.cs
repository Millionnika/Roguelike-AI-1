using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Дрон-компаньон игрока (столп K): следует за кораблём, автоматически стреляет
/// по ближайшему врагу через BaseDefenseBattery с фракцией Player.
/// Имеет прочность; после гибели возрождается через companionRespawnDelay у игрока.
/// </summary>
[DisallowMultipleComponent]
public sealed class CompanionDrone : MonoBehaviour
{
    private ShipDataSO shipData;
    private Transform playerTransform;
    private BaseDefenseBattery battery;
    private ShipDamageReceiver damageReceiver;
    private ShipDurabilityState durability;
    private SpriteRenderer fallbackRenderer;
    private Collider2D droneCollider;
    private Rigidbody2D droneBody;
    private bool isDead;
    private float respawnTimer;
    private float orbitPhase;

    public bool IsDead => isDead;
    public float RespawnRemaining => isDead ? Mathf.Max(0f, respawnTimer) : 0f;

    public void Initialize(ShipDataSO data, Transform player)
    {
        shipData = data;
        playerTransform = player;
        orbitPhase = Random.value * Mathf.PI * 2f;
        isDead = false;
        respawnTimer = 0f;

        EnsurePhysics();
        ResetDurability();

        damageReceiver = GetComponent<ShipDamageReceiver>();
        if (damageReceiver == null)
        {
            damageReceiver = gameObject.AddComponent<ShipDamageReceiver>();
        }

        BindDamageReceiver();

        battery = GetComponent<BaseDefenseBattery>();
        if (battery == null)
        {
            battery = gameObject.AddComponent<BaseDefenseBattery>();
        }

        battery.ConfigureFaction(CombatFaction.Player);
        battery.ConfigureLoadout(ResolveWeapons(), null);
    }

    private void Update()
    {
        if (shipData == null || playerTransform == null)
        {
            return;
        }

        if (isDead)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                Respawn();
            }

            return;
        }

        float distance = Mathf.Max(0.5f, shipData.companionFollowDistance);
        orbitPhase += Time.deltaTime * Mathf.Max(0f, shipData.companionOrbitSpeed);
        Vector3 offset = new Vector3(
            Mathf.Cos(orbitPhase) * distance * 0.55f,
            -distance + Mathf.Sin(orbitPhase) * distance * 0.25f,
            0f);
        Vector3 target = playerTransform.position + offset;
        float moveSpeed = Mathf.Max(1f, shipData.maxSpeed) * 1.35f;
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
    }

    private List<WeaponDataSO> ResolveWeapons()
    {
        List<WeaponDataSO> result = new List<WeaponDataSO>();
        if (shipData == null)
        {
            return result;
        }

        if (shipData.companionWeapons != null)
        {
            for (int i = 0; i < shipData.companionWeapons.Count; i++)
            {
                if (shipData.companionWeapons[i] != null)
                {
                    result.Add(shipData.companionWeapons[i]);
                }
            }
        }

        if (result.Count == 0 && shipData.startingWeapons != null)
        {
            for (int i = 0; i < shipData.startingWeapons.Count; i++)
            {
                if (shipData.startingWeapons[i] != null)
                {
                    result.Add(shipData.startingWeapons[i]);
                    break;
                }
            }
        }

        return result;
    }

    private void EnsurePhysics()
    {
        droneCollider = GetComponent<Collider2D>();
        if (droneCollider == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.3f;
            droneCollider = circle;
        }

        droneBody = GetComponent<Rigidbody2D>();
        if (droneBody == null)
        {
            droneBody = gameObject.AddComponent<Rigidbody2D>();
        }

        droneBody.bodyType = RigidbodyType2D.Kinematic;
        droneBody.gravityScale = 0f;
        droneCollider.enabled = true;
    }

    private void ResetDurability()
    {
        float total = shipData != null ? Mathf.Max(10f, shipData.companionMaxDurability) : 160f;
        durability = new ShipDurabilityState
        {
            MaxShield = total * 0.4f,
            Shield = total * 0.4f,
            MaxArmor = total * 0.3f,
            Armor = total * 0.3f,
            MaxHull = total * 0.3f,
            Hull = total * 0.3f
        };
    }

    private void BindDamageReceiver()
    {
        damageReceiver.Initialize(
            CombatFaction.Player,
            () => durability,
            state => durability = state,
            HandleDestroyed);
    }

    private void HandleDestroyed()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        respawnTimer = shipData != null ? Mathf.Max(0f, shipData.companionRespawnDelay) : 8f;
        SetCombatVisualActive(false);
    }

    private void Respawn()
    {
        ResetDurability();
        BindDamageReceiver();
        isDead = false;
        respawnTimer = 0f;
        if (playerTransform != null && shipData != null)
        {
            transform.position = playerTransform.position +
                Vector3.down * Mathf.Max(0.5f, shipData.companionFollowDistance);
        }

        SetCombatVisualActive(true);
    }

    private void SetCombatVisualActive(bool active)
    {
        if (battery != null)
        {
            battery.enabled = active;
        }

        if (droneCollider != null)
        {
            droneCollider.enabled = active;
        }

        if (fallbackRenderer == null)
        {
            fallbackRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (fallbackRenderer != null)
        {
            fallbackRenderer.enabled = active;
        }
    }
}
