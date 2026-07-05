using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[DefaultExecutionOrder(6000)]
public sealed class TestScene4AIDirectCombatBootstrap : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "TestScene4AI";
    [SerializeField] private bool skipHomeSector = true;

    private EncounterFlowController encounterFlowController;
    private SectorMapController sectorMapController;
    private bool combatJumpRequested;

    private void Start()
    {
        if (!IsTargetScene())
        {
            enabled = false;
            return;
        }

        encounterFlowController = GetComponent<EncounterFlowController>();
        sectorMapController = GetComponent<SectorMapController>();
        StartCoroutine(BeginCombatAfterBootstrap());
    }

    private IEnumerator BeginCombatAfterBootstrap()
    {
        yield return null;
        yield return null;

        if (!skipHomeSector || combatJumpRequested || encounterFlowController == null || sectorMapController == null)
        {
            yield break;
        }

        SectorMapNode currentNode = sectorMapController.CurrentNode;
        if (currentNode == null)
        {
            yield break;
        }

        if (!currentNode.isHome)
        {
            if (currentNode.encounter != null)
            {
                combatJumpRequested = true;
                encounterFlowController.SelectEncounter(currentNode.encounter);
                Debug.Log("[TestScene4AI] Started encounter for current combat sector.");
            }

            yield break;
        }

        IReadOnlyList<SectorMapNode> reachableNodes = sectorMapController.GetReachableNextNodes();
        if (reachableNodes == null || reachableNodes.Count == 0)
        {
            yield break;
        }

        SectorMapNode targetNode = FindPreferredCombatNode(reachableNodes);
        if (targetNode == null || targetNode.encounter == null)
        {
            yield break;
        }

        if (!sectorMapController.SelectNode(targetNode))
        {
            yield break;
        }

        combatJumpRequested = true;
        encounterFlowController.SelectEncounter(targetNode.encounter);
        Debug.Log("[TestScene4AI] Skipped home sector and started direct combat encounter.");
    }

    private static SectorMapNode FindPreferredCombatNode(IReadOnlyList<SectorMapNode> nodes)
    {
        SectorMapNode fallback = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            SectorMapNode node = nodes[i];
            if (node == null || node.encounter == null)
            {
                continue;
            }

            if (fallback == null)
            {
                fallback = node;
            }

            switch (node.encounter.nodeType)
            {
                case LocationNodeType.Combat:
                case LocationNodeType.Elite:
                case LocationNodeType.Boss:
                    return node;
            }
        }

        return fallback;
    }

    private bool IsTargetScene()
    {
        return SceneManager.GetActiveScene().name == targetSceneName;
    }
}
