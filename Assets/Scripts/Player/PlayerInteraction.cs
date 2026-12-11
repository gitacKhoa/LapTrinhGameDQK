using System;
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerToolController playerToolController;
    [SerializeField] private CellInteraction cellInteraction;
    
    private PlayerAnimationController animationController;


    // ==========================================
    // 2. TARGET DETECTION
    // ==========================================

    [Header("Target Detection")]

    [SerializeField] private LayerMask targetLayers;


    // BIẾN PUBLIC
    public Vector3Int TargetCell { get; private set; }

    public Vector2 FacingDirection =>
    animationController != null
        ? animationController.FacingDirection
        : Vector2.down;


    private void Awake()
    {
        
        mainCamera = Camera.main;
        playerController = GetComponent<PlayerController>();
        animationController = GetComponent<PlayerAnimationController>();
        gridManager = FindFirstObjectByType<GridManager>();
        cellInteraction = new CellInteraction(gridManager, animationController);
    }
    private void OnEnable()
    {
        playerController.RightClickRequested += Interact;
        playerController.AttackActionRequested += Attack;
    }

    void Start()
    {
    }

    void Update()
    {

    }

    public void Interact(Vector3 mousePos)
    {
        // Chuyển vị trí chuột từ Screen Space sang World Space
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(mousePos);

        UpdateFacingDirection(worldPos);

        // Tương tác với object và tile
        InteractWithObject(worldPos);
        InteractWithCell(worldPos);
    }

    public void Attack(Vector3 mousePos)
    {
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);

        Vector2 worldPosition = worldPos;

        Collider2D targetCollider =
        Physics2D.OverlapPoint(worldPosition, targetLayers);


        if (targetCollider == null)
        {
            return;
        }
        //goij ham  tuong tac voi object

        IDestroyable destroyable = targetCollider.GetComponentInParent<IDestroyable>();

        if (destroyable == null)
        {
            return;
        }

        if (!destroyable.CanDestroy(playerController)) // co the them bien kiem tra do manh cua riu
            return;

        destroyable.Destroy(playerController);
    }


    public void InteractWithCell(Vector3 worldPos)
    {
        Vector3Int cellPos = gridManager.WorldToCell(worldPos);

        cellInteraction.Interact(
            cellPos,
            PlayerToolController.ToolType.WateringCan
        );
    }

    public void InteractWithObject(Vector2 worldPosition)
    {
        Collider2D targetCollider =
            Physics2D.OverlapPoint(worldPosition, targetLayers);

        if (targetCollider == null)
            return;

        IInteractable interactable =
            targetCollider.GetComponentInParent<IInteractable>();

        if (interactable == null)
            return;

        if (!interactable.CanInteract(playerController))
            return;

        interactable.Interact(playerController);
    }

    //tính hướng
    private void UpdateFacingDirection(Vector3 worldPos)
    {
        Vector2 direction =
            (Vector2)(worldPos - transform.position);

        playerController.SetFacingDirection(direction);
    }
}
