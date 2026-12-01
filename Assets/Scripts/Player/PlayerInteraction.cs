using System;
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GridManager gridManager;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private PlayerController playerController;



    // ==========================================
    // 2. TARGET DETECTION
    // ==========================================

    [Header("Target Detection")]

    [SerializeField] private LayerMask targetLayers;


    // BIẾN PUBLIC
    public Vector3Int TargetCell { get; private set; }


    private void Awake()
    {
        
        mainCamera = Camera.main;
        playerController = GetComponent<PlayerController>();
    }
    private void OnEnable()
    {
        playerController.RightClickRequested += Interact;
    }
    void Start()
    {
        }

    // Update is called once per frame
    void Update()
    {

    }
    
    public void Interact(Vector3 mousePos)
    {
        //kiểm tra có tương tác trúng object không bằng collider

        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);

        Vector2 worldPosition = worldPos;
        Collider2D targetCollider =
        Physics2D.OverlapPoint(worldPosition, targetLayers);
         
        if (targetCollider == null) {
            //nếu ko có, kiểm tra ô có bị chiếm dụng không
            Vector3Int TargetCell = gridManager.WorldToCell(worldPos);

            if (gridManager.IsOccupiedByObject(TargetCell))
            {
                return;

            }

            else {                 //nếu không bị chiếm dụng, gọi hàm tương tác với ô đó

            }
            return;

        }

        

        // nếu có, kiểm tra xem object có thể tương tác không
        IInteractable interactable =
        targetCollider.GetComponentInParent<IInteractable>();

        if (interactable == null)
        {
            return;
        }


        if (!interactable.CanInteract(playerController))
            return;

        interactable.Interact(playerController);

    }

    public void Attack(Vector3 mousePos)
    {
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);

        Vector2 worldPosition = worldPos;

        Collider2D targetCollider =
        Physics2D.OverlapPoint(worldPosition, targetLayers);
    }

}
