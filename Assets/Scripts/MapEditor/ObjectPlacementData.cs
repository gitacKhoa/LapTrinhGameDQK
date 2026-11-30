
using UnityEngine;



public class ObjectPlacementData : MonoBehaviour
{
    [Header("Footprint")]
    [Min(1)] public int width = 1;
    [Min(1)] public int height = 1;

    [Header("Placement")]
    public Vector3 visualOffset = Vector3.zero;

    [Header("Runtime Placement Data")]
    [SerializeField, HideInInspector]
    private Vector3Int bottomLeftCell;

    [SerializeField, HideInInspector]
    private bool hasPlacementCell;  

    public Vector3Int BottomLeftCell => bottomLeftCell;
    public bool HasPlacementCell => hasPlacementCell;

    public void SetPlacementCell(Vector3Int cell)
    {
        bottomLeftCell = cell;
        hasPlacementCell = true;
    }
}
