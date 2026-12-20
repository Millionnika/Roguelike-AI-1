using SpaceFrontier.Player;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Док (верфь) рядом с базой: мировой объект, где игрок меняет корабль.
/// При подлёте показывает подсказку (авторенный дочерний объект Prompt),
/// по клавише E открывает меню выбора корабля (EquipmentMenu в режиме выбора).
/// Код отвечает только за поведение — визуал полностью авторенный.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShipDock : MonoBehaviour
{
    [Tooltip("Радиус, в котором работает док.")]
    [Min(0.5f)] [SerializeField] private float interactionRadius = 4f;

    [Tooltip("Дочерний объект подсказки (TMP в мире). Код только включает/выключает.")]
    private SpaceCombatSceneController sceneController;
    private GameObject promptObject;
    private bool playerInRange;

    private void Awake()
    {
        sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        Transform prompt = transform.Find("Prompt");
        if (prompt != null)
        {
            promptObject = prompt.gameObject;
        }

        SetPromptVisible(false);
    }

    private void Update()
    {
        if (sceneController == null)
        {
            sceneController = FindFirstObjectByType<SpaceCombatSceneController>();
        }

        PlayerShip player = sceneController != null ? sceneController.GetPlayerShipForExternalSystems() : null;
        bool inRange = player != null && player.Transform != null &&
            (player.Transform.position - transform.position).sqrMagnitude <= interactionRadius * interactionRadius;

        if (inRange != playerInRange)
        {
            playerInRange = inRange;
            SetPromptVisible(inRange);
        }

        if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (sceneController != null)
            {
                sceneController.OpenEquipmentShipSelection();
            }
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptObject != null)
        {
            promptObject.SetActive(visible);
        }
    }

    private void OnValidate()
    {
        interactionRadius = Mathf.Max(0.5f, interactionRadius);
    }
}