using TMPro;
using UnityEngine;

public partial class SpaceCombatSceneController
{
    private void BuildWorld()
    {
        worldRoot = new GameObject("SpaceWorld").transform;
        baseRoot = new GameObject("Bases").transform;
        baseRoot.SetParent(worldRoot, false);
        enemyRoot = new GameObject("Enemies").transform;
        enemyRoot.SetParent(worldRoot, false);
        projectileRoot = new GameObject("Projectiles").transform;
        projectileRoot.SetParent(worldRoot, false);

        BuildGate();
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private void BuildGate()
    {
        gateTransform = new GameObject("WarpGate").transform;
        gateTransform.SetParent(worldRoot, false);

        SpriteRenderer ringRenderer = gateTransform.gameObject.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = ringSprite;
        ringRenderer.color = new Color(0.47f, 0.86f, 1f, 0.9f);
        ringRenderer.sortingOrder = 3;
        gateTransform.localScale = new Vector3(1.2f, 1.2f, 1f);
        gateTransform.gameObject.SetActive(false);

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(gateTransform, false);
        SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = circleSprite;
        glowRenderer.color = new Color(0.18f, 0.55f, 0.85f, 0.18f);
        glowRenderer.sortingOrder = 2;
        glow.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

        GameObject countdownObject = new GameObject("CountdownWorldText");
        countdownObject.transform.SetParent(gateTransform, false);
        countdownObject.transform.localPosition = new Vector3(0f, homePortalCountdownTextHeight, 0f);
        homePortalCountdownWorldText = countdownObject.AddComponent<TextMeshPro>();
        homePortalCountdownWorldText.alignment = TextAlignmentOptions.Center;
        homePortalCountdownWorldText.enableWordWrapping = false;
        homePortalCountdownWorldText.fontSize = homePortalCountdownTextSize;
        homePortalCountdownWorldText.color = new Color(0.82f, 0.96f, 1f, 0.98f);
        homePortalCountdownWorldText.text = string.Empty;
        homePortalCountdownWorldText.gameObject.SetActive(false);
        MeshRenderer textRenderer = homePortalCountdownWorldText.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.sortingOrder = 6;
        }

        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }
}
