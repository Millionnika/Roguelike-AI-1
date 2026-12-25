using UnityEngine;

/// <summary>
/// Transfers the author-placed local offset of a prefab's WeaponVisualInstance onto its WeaponMount
/// so the turret rotates cleanly around its own center instead of swinging in a wide arc.
/// </summary>
public sealed class PrefabWeaponVisualPose : MonoBehaviour
{
    public Vector3 LocalPosition;
    public Vector3 LocalScale = Vector3.one;
    public bool MountOffsetApplied;

    public static PrefabWeaponVisualPose CaptureIfMissing(Transform mountTransform, GameObject existingVisual, Transform muzzleTransform)
    {
        if (mountTransform == null)
        {
            return null;
        }

        PrefabWeaponVisualPose pose = mountTransform.GetComponent<PrefabWeaponVisualPose>();
        if (pose == null)
        {
            pose = mountTransform.gameObject.AddComponent<PrefabWeaponVisualPose>();
            if (existingVisual != null)
            {
                Vector3 rawOffset = existingVisual.transform.localPosition;
                Vector3 s = existingVisual.transform.localScale;
                pose.LocalScale = (s.x > 0.0001f && s.y > 0.0001f && s.z > 0.0001f) ? s : Vector3.one;

                // Move the offset onto the mount itself in parent space so rotation pivots cleanly at the weapon center!
                if (rawOffset.sqrMagnitude > 0.0001f)
                {
                    mountTransform.localPosition += mountTransform.localRotation * Vector3.Scale(rawOffset, mountTransform.localScale);
                    pose.MountOffsetApplied = true;
                }
                pose.LocalPosition = Vector3.zero;
            }
            else
            {
                pose.LocalPosition = Vector3.zero;
                pose.LocalScale = Vector3.one;
            }
        }

        if (existingVisual != null)
        {
            WeaponDropShadow2D.EnsureOn(existingVisual);
        }

        return pose;
    }
}

/// <summary>
/// Soft world-space drop shadow under a weapon sprite so turrets pop crisply off the ship hull.
/// </summary>
[DisallowMultipleComponent]
public sealed class WeaponDropShadow2D : MonoBehaviour
{
    [SerializeField] private Vector2 worldOffset = new Vector2(0.08f, -0.10f);
    [SerializeField, Range(0f, 1f)] private float shadowAlpha = 0.55f;
    [SerializeField, Min(0.8f)] private float scaleMultiplier = 1.05f;

    private static Material sharedShadowMaterial;
    private SpriteRenderer sourceRenderer;
    private SpriteRenderer shadowRenderer;
    private Transform shadowTransform;

    private static Material GetSharedShadowMaterial()
    {
        if (sharedShadowMaterial == null)
        {
            sharedShadowMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }
        return sharedShadowMaterial;
    }

    public static void EnsureOn(GameObject weaponVisual)
    {
        if (weaponVisual == null) return;
        SpriteRenderer sr = weaponVisual.GetComponentInChildren<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        if (sr.gameObject.GetComponent<WeaponDropShadow2D>() != null) return;
        sr.gameObject.AddComponent<WeaponDropShadow2D>();
    }

    private void Awake()
    {
        sourceRenderer = GetComponent<SpriteRenderer>();
        if (sourceRenderer == null)
        {
            enabled = false;
            return;
        }

        Transform existing = transform.Find("WeaponShadow");
        if (existing != null)
        {
            shadowTransform = existing;
            shadowRenderer = existing.GetComponent<SpriteRenderer>();
        }
        else
        {
            GameObject go = new GameObject("WeaponShadow");
            go.transform.SetParent(transform, false);
            shadowTransform = go.transform;
            shadowRenderer = go.AddComponent<SpriteRenderer>();
            shadowRenderer.sharedMaterial = GetSharedShadowMaterial();
        }
        Sync();
    }

    private void LateUpdate()
    {
        Sync();
    }

    private void Sync()
    {
        if (sourceRenderer == null || shadowRenderer == null || shadowTransform == null) return;
        shadowRenderer.sprite = sourceRenderer.sprite;
        shadowRenderer.flipX = sourceRenderer.flipX;
        shadowRenderer.flipY = sourceRenderer.flipY;
        shadowRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
        shadowRenderer.sortingOrder = sourceRenderer.sortingOrder - 1;
        shadowRenderer.color = new Color(0f, 0f, 0f, shadowAlpha * sourceRenderer.color.a);
        shadowRenderer.enabled = sourceRenderer.enabled && sourceRenderer.sprite != null;
        shadowTransform.localScale = Vector3.one * scaleMultiplier;
        shadowTransform.position = new Vector3(
            transform.position.x + worldOffset.x,
            transform.position.y + worldOffset.y,
            transform.position.z + 0.01f);
    }
}
