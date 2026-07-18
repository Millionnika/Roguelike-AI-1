using UnityEngine;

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

    public void StopEmission()
    {
        emitting = false;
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
        }
    }
}