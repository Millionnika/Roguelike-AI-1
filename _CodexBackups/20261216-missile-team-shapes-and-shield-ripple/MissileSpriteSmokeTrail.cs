using UnityEngine;
using System.Collections.Generic;

[DisallowMultipleComponent]
public sealed class MissileSpriteSmokeTrail : MonoBehaviour
{
    [Header("Puff prefab")]
    [SerializeField] private GameObject puffPrefab;
    [SerializeField, Min(0.01f)] private float spawnInterval = 0.08f;
    [SerializeField, Min(0f)] private float randomOffset = 0.08f;
    [SerializeField] private bool spawnImmediately = true;

    private float timer;
    private bool emitting;
    private readonly List<GameObject> spawnedPuffs = new List<GameObject>();
    private Color teamTint = Color.white;

    private void OnEnable()
    {
        timer = 0f;
        emitting = true;
        if (spawnImmediately)
        {
            SpawnPuff();
        }
    }

    private void Update()
    {
        if (!emitting || puffPrefab == null)
        {
            return;
        }

        timer -= Time.deltaTime;
        float interval = Mathf.Max(0.01f, spawnInterval);
        while (timer <= 0f)
        {
            SpawnPuff();
            timer += interval;
        }
    }

    public void StopEmission(bool clearExistingPuffs = false)
    {
        emitting = false;
        if (!clearExistingPuffs)
        {
            return;
        }

        for (int i = spawnedPuffs.Count - 1; i >= 0; i--)
        {
            if (spawnedPuffs[i] != null)
            {
                Destroy(spawnedPuffs[i]);
            }
        }
        spawnedPuffs.Clear();
    }

    public void SetFactionTint(CombatFaction faction)
    {
        teamTint = faction == CombatFaction.Player
            ? new Color(0.34f, 0.82f, 1f, 1f)
            : faction == CombatFaction.Enemy
                ? new Color(1f, 0.42f, 0.22f, 1f)
                : Color.white;

        for (int i = spawnedPuffs.Count - 1; i >= 0; i--)
        {
            if (spawnedPuffs[i] == null)
            {
                spawnedPuffs.RemoveAt(i);
                continue;
            }

            ApplyFactionTint(spawnedPuffs[i]);
        }
    }

    private void SpawnPuff()
    {
        Vector2 offset = Random.insideUnitCircle * Mathf.Max(0f, randomOffset);
        GameObject puff = Instantiate(
            puffPrefab,
            transform.position + new Vector3(offset.x, offset.y, 0f),
            Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        if (puff != null)
        {
            float scale = Random.Range(0.82f, 1.18f);
            puff.transform.localScale *= scale;
            spawnedPuffs.Add(puff);
            ApplyFactionTint(puff);
        }
    }

    private void ApplyFactionTint(GameObject puff)
    {
        SpriteRenderer[] renderers = puff.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
            {
                continue;
            }

            Color color = renderers[i].color;
            renderers[i].color = new Color(color.r * teamTint.r, color.g * teamTint.g, color.b * teamTint.b, color.a);
        }
    }
}
