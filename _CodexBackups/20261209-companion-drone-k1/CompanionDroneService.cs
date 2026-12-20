using UnityEngine;

/// <summary>
/// Создаёт и уничтожает дрон-компаньон игрока при выдаче корабля (столп K).
/// Вызывается из CombatScenePlayerSetupService; в сцене ничего не настраивается.
/// </summary>
public static class CompanionDroneService
{
    private static CompanionDrone current;
    private static Sprite sharedFallbackSprite;

    public static CompanionDrone Current => current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
        sharedFallbackSprite = null;
    }

    public static void SyncWithShip(ShipDataSO shipData, Transform playerTransform, Transform parentRoot)
    {
        DestroyCurrent();

        if (shipData == null || !shipData.companionDroneEnabled || playerTransform == null)
        {
            return;
        }

        Transform root = parentRoot != null ? parentRoot : playerTransform.parent;
        Vector3 spawnPosition = playerTransform.position + Vector3.down * 2f;

        GameObject droneObject;
        if (shipData.companionDronePrefab != null)
        {
            droneObject = Object.Instantiate(shipData.companionDronePrefab, spawnPosition, Quaternion.identity, root);
        }
        else
        {
            droneObject = CreateFallbackDrone(root, shipData);
            droneObject.transform.position = spawnPosition;
        }

        droneObject.name = shipData.displayName + " Companion";

        current = droneObject.GetComponent<CompanionDrone>();
        if (current == null)
        {
            current = droneObject.AddComponent<CompanionDrone>();
        }

        current.Initialize(shipData, playerTransform);
    }

    public static void DestroyCurrent()
    {
        if (current != null)
        {
            Object.Destroy(current.gameObject);
        }

        current = null;
    }

    private static GameObject CreateFallbackDrone(Transform parent, ShipDataSO shipData)
    {
        GameObject droneObject = new GameObject("CompanionDrone");
        if (parent != null)
        {
            droneObject.transform.SetParent(parent, false);
        }

        SpriteRenderer spriteRenderer = droneObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetSharedFallbackSprite();
        spriteRenderer.color = shipData.accentColor;
        spriteRenderer.sortingOrder = 45;
        droneObject.transform.localScale = Vector3.one * 0.35f;
        return droneObject;
    }

    private static Sprite GetSharedFallbackSprite()
    {
        if (sharedFallbackSprite == null)
        {
            Texture2D texture = new Texture2D(16, 16);
            Color[] pixels = new Color[16 * 16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            sharedFallbackSprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0.5f), 16f);
        }

        return sharedFallbackSprite;
    }
}
