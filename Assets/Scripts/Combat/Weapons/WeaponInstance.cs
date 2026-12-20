using System;
using UnityEngine;

public sealed class WeaponInstance
{
    public WeaponDataSO Data { get; }
    public Transform OwnerTransform { get; }
    public Transform MuzzleTransform { get; set; }
    public CombatFaction OwnerFaction { get; }
    public GameObject OwnerObject { get; }

    public float CooldownRemaining { get; private set; }
    public float CooldownMultiplier { get; set; } = 1f;

    private Transform alternateMuzzleA;
    private Transform alternateMuzzleB;
    private int nextAlternateMuzzleIndex;

    public WeaponInstance(
        WeaponDataSO data,
        Transform ownerTransform,
        Transform muzzleTransform,
        CombatFaction ownerFaction,
        GameObject ownerObject)
    {
        Data = data;
        OwnerTransform = ownerTransform;
        MuzzleTransform = muzzleTransform != null ? muzzleTransform : ownerTransform;
        OwnerFaction = ownerFaction;
        OwnerObject = ownerObject;
    }

    public void ConfigureAlternateMuzzles(Transform first, Transform second)
    {
        alternateMuzzleA = first;
        alternateMuzzleB = second;
        nextAlternateMuzzleIndex = 0;
    }

    public bool SelectNextAlternateMuzzle()
    {
        ResolveAlternateMuzzlesIfNeeded();
        if (alternateMuzzleA == null && alternateMuzzleB == null)
        {
            return false;
        }

        Transform selected = (nextAlternateMuzzleIndex++ % 2 == 0 ? alternateMuzzleA : alternateMuzzleB);
        if (selected == null)
        {
            selected = alternateMuzzleA != null ? alternateMuzzleA : alternateMuzzleB;
        }

        if (selected == null)
        {
            return false;
        }

        MuzzleTransform = selected;
        return true;
    }

    private void ResolveAlternateMuzzlesIfNeeded()
    {
        if (alternateMuzzleA != null || alternateMuzzleB != null)
        {
            return;
        }

        Transform mount = GetAimMountTransform();
        if (mount == null)
        {
            return;
        }

        Transform visual = FindDescendant(mount, "WeaponVisualInstance");
        if (visual == null)
        {
            return;
        }

        ConfigureAlternateMuzzles(
            FindDescendant(visual, "Muzzle_Left"),
            FindDescendant(visual, "Muzzle_Right"));
    }

    private static Transform FindDescendant(Transform root, string objectName)
    {
        if (root == null || string.IsNullOrEmpty(objectName))
        {
            return null;
        }

        if (string.Equals(root.name, objectName, StringComparison.OrdinalIgnoreCase))
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDescendant(root.GetChild(i), objectName);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    public float EffectiveCooldown
    {
        get
        {
            if (Data == null)
            {
                return 0f;
            }

            float cooldown = Data.cooldown > 0f ? Data.cooldown : Data.fireRate;
            return Mathf.Max(0.01f, cooldown * Mathf.Max(0.01f, CooldownMultiplier));
        }
    }

    public float EffectiveMaxRange
    {
        get
        {
            return GetEffectiveMaxRange(0f);
        }
    }

    public float GetEffectiveMaxRange(float bonusRange)
    {
        if (Data == null)
        {
            return 0f;
        }

        float range;
        if (Data.maxRange > 0f)
        {
            range = Data.maxRange;
        }
        else if (Data.projectileMaxDistance > 0f)
        {
            range = Data.projectileMaxDistance;
        }
        else
        {
            range = 6f;
        }

        return Mathf.Max(0f, range * (1f + Mathf.Max(0f, bonusRange)));
    }

    public void Tick(float deltaTime)
    {
        CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Mathf.Max(0f, deltaTime));
    }

    public bool CanFireAt(Vector3 targetWorldPosition)
    {
        return CanFireAt(targetWorldPosition, 0f);
    }

    public bool CanFireAt(Vector3 targetWorldPosition, float targetRadius)
    {
        return CanFireAt(targetWorldPosition, targetRadius, 0f);
    }

    public bool CanFireAt(Vector3 targetWorldPosition, float targetRadius, float bonusRange)
    {
        if (Data == null || OwnerTransform == null || CooldownRemaining > 0f)
        {
            return false;
        }

        Vector3 origin = GetMuzzlePosition();
        Vector2 toTarget = (Vector2)(targetWorldPosition - origin);
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return true;
        }

        float range = GetEffectiveMaxRange(bonusRange);
        float reach = Mathf.Max(0f, range + Mathf.Max(0f, targetRadius));
        if (reach > 0f && toTarget.sqrMagnitude > reach * reach)
        {
            return false;
        }

        float clampedArc = Mathf.Clamp(Data.firingAngle, 0f, 360f);
        if (clampedArc < 359.9f)
        {
            Vector2 forward = GetArcCenterDirection();
            if (Vector2.Angle(forward, toTarget.normalized) > clampedArc * 0.5f)
            {
                return false;
            }
        }

        return true;
    }

    public bool BeginFire()
    {
        if (CooldownRemaining > 0f || Data == null)
        {
            return false;
        }

        CooldownRemaining = EffectiveCooldown;
        return true;
    }

    public bool FireAt(Vector3 targetWorldPosition, Func<Vector2, bool> fireAction)
    {
        if (!CanFireAt(targetWorldPosition) || !BeginFire())
        {
            return false;
        }

        Vector2 direction = GetShotDirectionTo(targetWorldPosition);
        return fireAction != null && fireAction(direction);
    }

    public bool FireDirection(Vector2 direction, Func<Vector2, bool> fireAction)
    {
        if (Data == null || CooldownRemaining > 0f || fireAction == null)
        {
            return false;
        }

        if (!BeginFire())
        {
            return false;
        }

        Vector2 normalized = direction.sqrMagnitude > 0.0001f ? direction.normalized : GetForwardDirection();
        return fireAction(ApplySpread(normalized));
    }

    public Vector3 GetMuzzlePosition()
    {
        Transform muzzle = MuzzleTransform != null ? MuzzleTransform : OwnerTransform;
        return muzzle != null ? muzzle.position : Vector3.zero;
    }

    public Vector2 GetForwardDirection()
    {
        Transform muzzle = MuzzleTransform != null ? MuzzleTransform : OwnerTransform;
        if (muzzle == null)
        {
            return Vector2.up;
        }

        Vector2 forward = muzzle.up;
        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = Vector2.up;
        }

        return forward.normalized;
    }

    public Vector2 GetArcCenterDirection()
    {
        Transform arcRoot = GetArcRootTransform();
        if (arcRoot == null)
        {
            return Vector2.up;
        }

        Vector2 forward = arcRoot.up;
        if (forward.sqrMagnitude <= 0.0001f)
        {
            forward = Vector2.up;
        }

        return forward.normalized;
    }

    public Transform GetAimMountTransform()
    {
        Transform muzzle = MuzzleTransform != null ? MuzzleTransform : OwnerTransform;
        if (muzzle == null)
        {
            return null;
        }

        Transform current = muzzle;
        while (current != null && current != OwnerTransform)
        {
            if (IsWeaponMountName(current.name) || IsWeaponSlotName(current.name))
            {
                return current;
            }

            current = current.parent;
        }

        return muzzle.parent != null ? muzzle.parent : muzzle;
    }

    public Transform GetArcRootTransform()
    {
        Transform mount = GetAimMountTransform();
        if (mount == null)
        {
            return OwnerTransform;
        }

        Transform parent = mount.parent;
        if (parent != null && IsWeaponSlotName(parent.name))
        {
            return parent;
        }

        return OwnerTransform != null ? OwnerTransform : mount;
    }

    public Vector2 GetShotDirectionTo(Vector3 targetWorldPosition)
    {
        Vector2 origin = GetMuzzlePosition();
        Vector2 toTarget = (Vector2)targetWorldPosition - origin;
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            toTarget = GetForwardDirection();
        }

        Vector2 baseDirection = toTarget.normalized;
        return ApplySpread(baseDirection);
    }

    public Vector2 ApplySpread(Vector2 baseDirection)
    {
        if (Data == null)
        {
            return baseDirection;
        }

        float spread = Mathf.Max(0f, Data.spreadAngle);
        if (spread <= 0f)
        {
            return baseDirection;
        }

        float halfSpread = spread * 0.5f;
        float offset = UnityEngine.Random.Range(-halfSpread, halfSpread);
        return (Quaternion.Euler(0f, 0f, offset) * baseDirection).normalized;
    }

    private static bool IsWeaponMountName(string name)
    {
        return !string.IsNullOrEmpty(name) &&
               name.IndexOf("weaponmount", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsWeaponSlotName(string name)
    {
        return !string.IsNullOrEmpty(name) &&
               name.IndexOf("weaponslot", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
