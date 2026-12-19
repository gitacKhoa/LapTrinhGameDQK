using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D), typeof(ObjectPlacementData))]
public sealed class AnimalPen : MonoBehaviour, IInteractable
{
    [SerializeField, Min(1)] private int repairPrice = 1500;
    [SerializeField] private Tilemap fence;
    [SerializeField] private TileBase fenceTile;
    [SerializeField] private Vector3Int[] gaps;
    [SerializeField] private SpriteRenderer shelter;
    [SerializeField] private Color brokenColor = new Color(0.63f, 0.54f, 0.48f);
    [SerializeField] private Color repairedColor = Color.white;
    [SerializeField] private AnimalData[] species;
    [SerializeField] private FarmAnimal[] animals;

    public bool IsRepaired { get; private set; }
    public int RepairPrice => repairPrice;
    internal AnimalData[] Species => species;
    internal FarmAnimal[] Animals => animals;
    internal BoxCollider2D Hitbox { get; private set; }
    internal BoxCollider2D ShelterHitbox { get; private set; }

    private void Awake()
    {
        Hitbox = GetComponent<BoxCollider2D>();
        ShelterHitbox = shelter.GetComponent<BoxCollider2D>();
        SetRepaired(false);
    }

    internal void SetRepaired(bool repaired)
    {
        IsRepaired = repaired;
        foreach (var cell in gaps) fence.SetTile(cell, repaired ? fenceTile : null);
        shelter.color = fence.color = repaired ? repairedColor : brokenColor;
    }

    internal bool Contains(FarmAnimal animal) => animal != null && Array.IndexOf(animals, animal) >= 0;

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && !player.IsBusy && player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerHusbandry>(out var owner))
            owner.Open(this);
    }
}
