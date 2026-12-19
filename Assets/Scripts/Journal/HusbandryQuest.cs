using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Journal/Husbandry Quest")]
public sealed class HusbandryQuest : JournalQuest
{
    [SerializeField] private HusbandryAction action;
    public HusbandryAction Action => action;
    public override JournalLine Line => JournalLine.Husbandry;

    public override bool Matches(in JournalEvent signal) => signal.Husbandry == action;
}
