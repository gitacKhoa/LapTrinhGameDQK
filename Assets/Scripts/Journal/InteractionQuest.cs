using UnityEngine;

[CreateAssetMenu(menuName = "Living Farm/Journal/Interaction Quest")]
public sealed class InteractionQuest : JournalQuest
{
    public JournalTarget target;

    public override bool Matches(in JournalEvent signal) =>
        target != null && signal.Interaction == target;
}
