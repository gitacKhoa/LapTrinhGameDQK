using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(NPCWander), typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class FarmAnimal : MonoBehaviour, IInteractable
{
    [SerializeField] private string saveId;
    [SerializeField] private AnimalData data;
    [SerializeField] private Vector2 stallOffset;

    private NPCWander wander;
    private BoxCollider2D hitbox;
    private Vector3 origin;

    public AnimalData Data => data;
    internal string SaveId => saveId;
    internal bool InPen { get; private set; }
    internal int LastCollectedDay { get; private set; }
    internal BoxCollider2D Hitbox => hitbox;

    private void Awake()
    {
        wander = GetComponent<NPCWander>();
        hitbox = GetComponent<BoxCollider2D>();
        origin = transform.position;
    }

    public bool CanInteract(PlayerController player) =>
        isActiveAndEnabled && player != null && !player.IsBusy && player.gameObject.scene == gameObject.scene;

    public void Interact(PlayerController player)
    {
        if (CanInteract(player) && player.TryGetComponent<PlayerHusbandry>(out var owner))
            owner.Open(this);
    }

    internal void WaitForPlayer(bool waiting)
    {
        wander.SetTalking(waiting);
        if (waiting && TryGetComponent<AnimalVoice>(out var voice)) voice.Respond();
    }

    // Ngày 0 trong bản lưu là con vật chưa thu lần nào, kể cả khi đổi chu kỳ sản xuất.
    internal bool IsReady(int day) => InPen &&
        (LastCollectedDay == 0 || day - LastCollectedDay >= data.ProductIntervalDays);

    internal void Collect(int day)
    {
        if (IsReady(day)) LastCollectedDay = day;
    }

    internal void SetResidence(AnimalPen pen, int lastCollected)
    {
        LastCollectedDay = lastCollected;
        if (InPen == (pen != null)) return;
        InPen = pen != null;
        // Trong chuồng dùng va chạm của hàng rào, không để thân vật lý đẩy con vật ra ngoài.
        hitbox.isTrigger = InPen;
        var position = InPen ? pen.transform.TransformPoint(stallOffset) : origin;
        wander.Relocate(position, InPen);
    }
}
