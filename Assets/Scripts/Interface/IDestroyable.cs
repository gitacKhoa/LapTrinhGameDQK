// Resource nodes own their state. Only the tool handler knows who hit them and how.
public interface IDestroyable
{
    bool CanTakeHit { get; }
    void ApplyHit(int damage = 1);
}
