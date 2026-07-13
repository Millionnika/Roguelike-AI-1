using System.Collections.Generic;
using UnityEngine;

internal static class CombatSceneCleanupService
{
    public static void ClearCombatRuntime(
        List<EnemyShip> enemies,
        IPoolService poolService,
        Transform projectileRoot,
        List<EnemyBaseLair> activeEnemyBases,
        Transform baseRoot,
        ref AlliedRepairBase alliedRepairBaseInstance)
    {
        ClearEnemies(enemies, poolService);
        ClearProjectiles(projectileRoot);
        ClearBases(activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
    }

    public static void ClearEnemies(List<EnemyShip> enemies, IPoolService poolService)
    {
        if (enemies == null)
        {
            return;
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || enemy.Transform == null)
            {
                continue;
            }

            if (enemy.Prefab != null && poolService != null)
            {
                poolService.Return(enemy.Prefab, enemy.Transform.gameObject);
            }
            else
            {
                Object.Destroy(enemy.Transform.gameObject);
            }
        }

        enemies.Clear();
    }

    public static void ClearProjectiles(Transform projectileRoot)
    {
        if (projectileRoot == null)
        {
            return;
        }

        List<Transform> children = new List<Transform>();
        for (int i = 0; i < projectileRoot.childCount; i++)
        {
            children.Add(projectileRoot.GetChild(i));
        }

        for (int i = 0; i < children.Count; i++)
        {
            ProjectileBehaviour projectile = children[i].GetComponent<ProjectileBehaviour>();
            if (projectile != null)
            {
                projectile.ForceDespawn();
            }
            else
            {
                Object.Destroy(children[i].gameObject);
            }
        }
    }

    public static void ClearBases(
        List<EnemyBaseLair> activeEnemyBases,
        Transform baseRoot,
        ref AlliedRepairBase alliedRepairBaseInstance)
    {
        if (activeEnemyBases != null)
        {
            for (int i = activeEnemyBases.Count - 1; i >= 0; i--)
            {
                EnemyBaseLair lair = activeEnemyBases[i];
                if (lair != null)
                {
                    Object.Destroy(lair.gameObject);
                }
            }

            activeEnemyBases.Clear();
        }

        if (alliedRepairBaseInstance != null)
        {
            Object.Destroy(alliedRepairBaseInstance.gameObject);
            alliedRepairBaseInstance = null;
        }

        if (baseRoot != null)
        {
            for (int i = baseRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = baseRoot.GetChild(i);
                if (child != null)
                {
                    Object.Destroy(child.gameObject);
                }
            }
        }
    }
}
