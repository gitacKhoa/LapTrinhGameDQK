using UnityEngine;
using Anim = PlayerAnimationController.Anim;
using Tool = PlayerToolController.ToolType;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(PlayerToolController), typeof(PlayerData))]
public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerToolController playerToolController;

    [Header("Target Detection")]
    [SerializeField] private InteractionConfig config;
    [SerializeField] private TargetSelector selectorPrefab;
    [SerializeField] private LayerMask targetLayers = ~0;

    private CellInteraction cellInteraction;
    private PlayerInventory inventory;
    private PlayerData vitals;
    private PlayerAudio playerAudio;
    private PlayerAnimationController animationController;

    internal GridManager BoundGrid => gridManager;
    internal event System.Action<NpcDialogue> DialogueRequested;
    internal event System.Action<ToolSmith> SmithRequested;
    internal void RequestSmith(ToolSmith smith) => SmithRequested?.Invoke(smith);

    internal void RequestDialogue(NpcDialogue speaker) => DialogueRequested?.Invoke(speaker);

    public Vector3Int TargetCell { get; private set; }
    public Vector2 FacingDirection => playerController != null
        ? playerController.FacingDirection : Vector2.down;

    private void Awake()
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();
        if (playerToolController == null) playerToolController = GetComponent<PlayerToolController>();
        animationController = GetComponentInChildren<PlayerAnimationController>(true);
        inventory = GetComponent<PlayerInventory>();
        vitals = GetComponent<PlayerData>();
        TryGetComponent(out playerAudio);
        if (config == null) Debug.LogError("PlayerInteraction: thiếu Interaction Config.", this);
        BindSceneReferences();
    }

    private void Start()
    {
        // Grid có thể được bật sau Player. Bước chân cần đọc mặt đất trước lần bấm chuột đầu tiên.
        if (gridManager == null || mainCamera == null) BindSceneReferences();
        TargetSelector.Attach(this, selectorPrefab);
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
        if (animationController != null) animationController.CancelPendingImpact();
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
            ? new CellInteraction(gridManager, inventory, GetComponent<PlayerJournal>()?.Events, playerAudio) : null;
    }

    public bool CanReach(Vector2 point) => isActiveAndEnabled && config != null &&
        InteractionRange.Contains(transform.position, point, config.radius);

    // Chỉ căn hình đánh dấu theo ô. Kiểm tra tầm với trên đúng điểm bấm như Interact/Attack.
    public bool TryPreview(Vector2 screenPosition, out Vector3 center, out bool inRange)
    {
        center = default;
        inRange = false;
        if (vitals.IsExhausted || mainCamera == null || gridManager == null || gridManager.gameObject.scene != gameObject.scene ||
            !TryGetWorldPosition(screenPosition, out var point)) return false;
        var cell = gridManager.WorldToCell(point);
        center = gridManager.CellToWorld(cell);
        inRange = CanReach(point) && (cellInteraction?.CanTarget(cell) ?? true);
        return true;
    }

    private bool TryGetWorldPosition(Vector3 screenPosition, out Vector3 worldPosition)
    {
        worldPosition = default;
        if (!isActiveAndEnabled || playerController == null || playerController.NavigationBlocked) return false;
        if (mainCamera == null || mainCamera.gameObject.scene != gameObject.scene ||
            gridManager == null || gridManager.gameObject.scene != gameObject.scene)
            BindSceneReferences();
        if (mainCamera == null || !mainCamera.pixelRect.Contains(screenPosition) ||
            (inventory != null && inventory.BlocksPointer(screenPosition))) return false;

        var plane = new Plane(Vector3.forward, transform.position);
        var ray = mainCamera.ScreenPointToRay(screenPosition);
        if (!plane.Raycast(ray, out float distance)) return false;
        worldPosition = ray.GetPoint(distance);
        return true;
    }

    public void Interact(Vector3 mousePos)
    {
        if (!TryGetWorldPosition(mousePos, out var worldPos) || !CanReach(worldPos)) return;
        if (vitals.IsExhausted)
        {
            InteractWithObject(worldPos);
            return;
        }
        UpdateFacingDirection(worldPos);
        if (!InteractWithObject(worldPos)) InteractWithCell(worldPos);
    }

    public void Attack(Vector3 mousePos)
    {
        if (vitals.IsExhausted || !TryGetWorldPosition(mousePos, out var worldPos) || !CanReach(worldPos)) return;
        if (gridManager != null && playerToolController.CurrentTool == Tool.Pickaxe &&
            gridManager.TryGetSprinkler(gridManager.WorldToCell(worldPos), out _))
        {
            UpdateFacingDirection(worldPos);
            InteractWithCell(worldPos);
            return;
        }
        var destroyable = FindTarget<IDestroyable>(worldPos, out _);
        // The visible top of a rock can be outside its small foot collider.
        if (destroyable == null && gridManager != null &&
            gridManager.TryGetPlacedObject(gridManager.WorldToCell(worldPos), out var placed) &&
            (targetLayers.value & (1 << placed.gameObject.layer)) != 0)
            destroyable = placed.GetComponent<IDestroyable>();
        if (destroyable is BushController bush)
        {
            if (BushHandler.Execute(bush, playerToolController, config, ActionAt(worldPos, bush)))
                UpdateFacingDirection(worldPos);
            return;
        }
        var tool = playerToolController.CurrentTool;
        if (!PickaxeHandler.CanHit(destroyable, tool)) return;
        UpdateFacingDirection(worldPos);
        PickaxeHandler.Execute(destroyable, tool, config.Damage(tool) * playerToolController.DamageMultiplier(tool), ActionAt(worldPos, destroyable, tool));
    }

    public void InteractWithCell(Vector3 worldPos)
    {
        if (!CanReach(worldPos) || playerController == null || playerController.IsBusy ||
            playerToolController == null) return;
        if (gridManager == null || gridManager.gameObject.scene != gameObject.scene)
            BindSceneReferences();
        if (gridManager == null || cellInteraction == null) return;

        TargetCell = gridManager.WorldToCell(worldPos);
        cellInteraction.Interact(TargetCell, playerToolController.CurrentTool, ActionAt(worldPos));
    }

    // True means an object owns this click, even when its gameplay condition rejects it.
    public bool InteractWithObject(Vector2 worldPosition)
    {
        if (!CanReach(worldPosition) || playerController == null || playerController.NavigationBlocked) return false;
        if (vitals.IsExhausted)
        {
            // NPC đi ngang qua không được che mất cửa về nhà.
            var entrance = FindTarget<HomeEntrance>(worldPosition, out _);
            if (entrance == null) return false;
            entrance.Interact(playerController);
            return true;
        }
        var interactable = FindTarget<IInteractable>(worldPosition, out var bush);
        if (interactable == null)
        {
            if (bush == null) return false;
            BushHandler.Execute(bush, playerToolController, config, ActionAt(worldPosition, bush));
            return true; // Không cuốc/tưới/gieo xuyên qua bụi, kể cả khi đang cầm vật phẩm.
        }
        if (interactable.CanInteract(playerController)) interactable.Interact(playerController);
        return true;
    }

    // Di chuột không đổi mục tiêu giữa chừng, nhưng nếu nhân vật bị đẩy ra xa
    // trước khung hình tiếp xúc thì không trừ đồ, gây sát thương hay ghi tiến độ.
    private PlayToolAction ActionAt(Vector2 point, IDestroyable target = null, Tool tool = Tool.None) => (motion, impact) =>
    {
        if (vitals.IsExhausted || animationController == null || !animationController.isActiveAndEnabled) return false;
        bool started = animationController.TryPlayAction(motion, config.actionDuration, () =>
        {
            if (this == null || !CanReach(point) || vitals.IsExhausted ||
                (inventory != null && inventory.BlocksGameplay)) return;
            if (!impact()) return;
            vitals.SpendWorkStamina(config.StaminaCost(motion));
            if (playerAudio != null && target != null) PlayResourceImpact(target, tool);
        });
        if (started && playerAudio != null && motion is Anim.Hoe or Anim.Chop or Anim.Mine)
            playerAudio.Swing();
        return started;
    };

    private void PlayResourceImpact(IDestroyable target, Tool tool)
    {
        // Lấy vị trí đối tượng thực, kể cả khi cú đánh vừa tắt collider/đối tượng.
        if (target is not Component node || node == null) return;
        var position = node.transform.position;
        switch (target)
        {
            case TreeInteraction:
                playerAudio.PlayAt(WorldSound.Chop, position);
                if (!target.CanTakeHit) playerAudio.PlayAt(WorldSound.TreeFall, position);
                break;
            case RockInteraction:
                playerAudio.PlayAt(tool == Tool.Hammer ? WorldSound.Hammer : WorldSound.Mine, position);
                if (!target.CanTakeHit) playerAudio.PlayAt(WorldSound.RockBreak, position);
                break;
            case BushController when !target.CanTakeHit:
                playerAudio.PlayAt(WorldSound.BushBreak, position);
                break;
        }
    }

    private T FindTarget<T>(Vector2 worldPosition, out BushController bush) where T : class
    {
        bush = null;
        // A player trigger or decorative collider must not hide an actionable object.
        foreach (var hit in Physics2D.OverlapPointAll(worldPosition, targetLayers))
        {
            if (hit.gameObject.scene != gameObject.scene ||
                hit.GetComponentInParent<PlayerController>() != null) continue;
            if (bush == null && hit.TryGetComponent<BushController>(out var candidate) &&
                candidate.isActiveAndEnabled) bush = candidate;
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
