using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(PlayerToolController))]
public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerToolController playerToolController;

    [Header("Target Detection")]
    [SerializeField] private LayerMask targetLayers = ~0;

    private CellInteraction cellInteraction;
    private PickaxeHandler pickaxeHandler;
    private PlayerAnimationController animationController;

    public Vector3Int TargetCell { get; private set; }
    public Vector2 FacingDirection => playerController != null
        ? playerController.FacingDirection : Vector2.down;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (playerToolController == null) playerToolController = GetComponent<PlayerToolController>();
        animationController = GetComponentInChildren<PlayerAnimationController>(true);
        pickaxeHandler = new PickaxeHandler(animationController);
        BindSceneReferences();
    }

    private void OnEnable()
    {
        BindSceneReferences();
        if (playerController == null) return;
        playerController.RightClickRequested += Interact;
        playerController.AttackActionRequested += Attack;
    }

    private void OnDisable()
    {
        if (playerController == null) return;
        playerController.RightClickRequested -= Interact;
        playerController.AttackActionRequested -= Attack;
    }

    private void BindSceneReferences()
    {
        // Never pick a grid or camera from a different additively loaded scene.
        if (gridManager != null && gridManager.gameObject.scene != gameObject.scene)
            gridManager = null;
        if (mainCamera != null && mainCamera.gameObject.scene != gameObject.scene)
            mainCamera = null;

        if (gridManager == null || mainCamera == null)
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (gridManager == null)
                {
                    foreach (var candidate in root.GetComponentsInChildren<GridManager>())
                    {
                        if (!candidate.isActiveAndEnabled) continue;
                        gridManager = candidate;
                        break;
                    }
                }
                if (mainCamera == null)
                {
                    foreach (var candidate in root.GetComponentsInChildren<Camera>())
                    {
                        if (!candidate.isActiveAndEnabled || !candidate.CompareTag("MainCamera")) continue;
                        mainCamera = candidate;
                        break;
                    }
                }
            }
        }
        cellInteraction = gridManager != null
            ? new CellInteraction(gridManager, animationController, GetComponent<PlayerInventory>(),
                GetComponent<PlayerJournal>()?.Events) : null;
    }

    private bool TryGetWorldPosition(Vector3 screenPosition, out Vector3 worldPosition)
    {
        worldPosition = default;
        if (!isActiveAndEnabled || playerController == null || playerController.IsBusy) return false;
        if (mainCamera == null || mainCamera.gameObject.scene != gameObject.scene ||
            gridManager == null || gridManager.gameObject.scene != gameObject.scene)
            BindSceneReferences();
        if (mainCamera == null) return false;

        var plane = new Plane(Vector3.forward, transform.position);
        var ray = mainCamera.ScreenPointToRay(screenPosition);
        if (!plane.Raycast(ray, out float distance)) return false;
        worldPosition = ray.GetPoint(distance);
        return true;
    }

    public void Interact(Vector3 mousePos)
    {
        if (!TryGetWorldPosition(mousePos, out var worldPos)) return;
        UpdateFacingDirection(worldPos);
        if (!InteractWithObject(worldPos)) InteractWithCell(worldPos);
    }

    public void Attack(Vector3 mousePos)
    {
        if (!TryGetWorldPosition(mousePos, out var worldPos)) return;
        var destroyable = FindTarget<IDestroyable>(worldPos);
        // The visible top of a rock can be outside its small foot collider.
        if (destroyable == null && gridManager != null &&
            gridManager.TryGetPlacedObject(gridManager.WorldToCell(worldPos), out var placed) &&
            (targetLayers.value & (1 << placed.gameObject.layer)) != 0)
            destroyable = placed.GetComponent<IDestroyable>();
        var tool = playerToolController.CurrentTool;
        if (!PickaxeHandler.CanHit(destroyable, tool)) return;
        UpdateFacingDirection(worldPos);
        pickaxeHandler.Execute(destroyable, tool);
    }

    public void InteractWithCell(Vector3 worldPos)
    {
        if (!isActiveAndEnabled || playerController == null || playerController.IsBusy ||
            playerToolController == null) return;
        if (gridManager == null || gridManager.gameObject.scene != gameObject.scene)
            BindSceneReferences();
        if (gridManager == null || cellInteraction == null) return;

        TargetCell = gridManager.WorldToCell(worldPos);
        cellInteraction.Interact(TargetCell, playerToolController.CurrentTool);
    }

    // True means an object owns this click, even when its gameplay condition rejects it.
    public bool InteractWithObject(Vector2 worldPosition)
    {
        if (!isActiveAndEnabled || playerController == null || playerController.IsBusy) return false;
        var interactable = FindTarget<IInteractable>(worldPosition);
        if (interactable == null) return false;
        if (interactable.CanInteract(playerController)) interactable.Interact(playerController);
        return true;
    }

    private T FindTarget<T>(Vector2 worldPosition) where T : class
    {
        // A player trigger or decorative collider must not hide an actionable object.
        foreach (var hit in Physics2D.OverlapPointAll(worldPosition, targetLayers))
        {
            if (hit.gameObject.scene != gameObject.scene ||
                hit.GetComponentInParent<PlayerController>() != null) continue;
            var target = hit.GetComponentInParent<T>();
            if (target is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
            if (target != null) return target;
        }
        return null;
    }

    private void UpdateFacingDirection(Vector3 worldPos)
    {
        playerController.SetFacingDirection((Vector2)(worldPos - transform.position));
    }
}
