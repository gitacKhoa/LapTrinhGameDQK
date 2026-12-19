using Unity.Cinemachine;
using UnityEngine;

// Timeline điều khiển các tỷ lệ trên rig riêng. Không ghi đè Animator Controller của nhân vật.
[DisallowMultipleComponent, RequireComponent(typeof(Animator))]
public sealed class CutsceneStaging : MonoBehaviour
{
    [System.Serializable]
    private sealed class Villager
    {
        [SerializeField] internal NPCWander actor;
        [SerializeField] internal Transform mark;
        private Rigidbody2D body;
        private Vector3 home;
        private bool active, wandering, simulated;

        internal void Place(Vector3 target)
        {
            active = actor.gameObject.activeSelf;
            wandering = actor.enabled;
            home = actor.transform.position;
            body = actor.GetComponent<Rigidbody2D>();
            simulated = body.simulated;
            actor.enabled = false;
            actor.gameObject.SetActive(true);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            actor.transform.position = target;
            actor.PoseForCutscene(Vector2.down, false);
        }

        internal void Restore()
        {
            if (actor == null) return;
            actor.transform.position = home;
            body.position = home;
            body.simulated = simulated;
            actor.gameObject.SetActive(active);
            actor.enabled = wandering;
        }
    }

    [SerializeField] private BoxCollider2D plaza;
    [SerializeField] private Transform handover;
    [SerializeField] private CinemachineBrain brain;
    [SerializeField, Min(1)] private int pixelsPerUnit = 16;
    [SerializeField, Tooltip("Người đầu tiên là đại diện của làng.")] private Villager[] villagers;
    [Header("Animation Track")]
    [SerializeField, Range(0, 1)] private float walk, approach, bars, shade;
    private Rigidbody2D body;
    private PlayerAnimationController animationDriver;
    private PlayerMovement movement;
    private Vector3 start, finish, originalPosition;
    private Vector2 originalFacing;
    private bool movementEnabled, arrived;
    private float previousApproach;

    internal float Bars => bars;
    internal float Shade => shade;
    internal bool Ready
    {
        get
        {
            if (!plaza || !plaza.isTrigger || !handover || !brain || villagers == null ||
                villagers.Length < 3 || villagers.Length > 5) return false;
            foreach (var person in villagers)
                if (!person.actor || !person.mark) return false;
            return true;
        }
    }

    internal void Begin(PlayerController player, Vector3 entryPosition)
    {
        body = player.GetComponent<Rigidbody2D>();
        movement = player.GetComponent<PlayerMovement>();
        animationDriver = player.GetComponent<PlayerAnimationController>();
        movementEnabled = movement.enabled;
        movement.enabled = false;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        originalPosition = player.transform.position;
        originalFacing = animationDriver.FacingDirection;
        start = entryPosition;
        if (start != originalPosition)
        {
            player.transform.position = start;
            CinemachineCore.OnTargetObjectWarped(player.transform, start - originalPosition);
        }
        finish = Snap(plaza.bounds.center);
        arrived = false;
        previousApproach = walk = approach = bars = shade = 0;
        foreach (var person in villagers) person.Place(Snap(person.mark.position));
        animationDriver.SetMovement((finish - start).normalized);
        CinemachineCore.CameraUpdatedEvent.AddListener(SnapCamera);
    }

    private Vector3 Snap(Vector3 p) => new(
        Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit,
        Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit, p.z);

    private void SnapCamera(CinemachineBrain updated)
    {
        if (updated == brain) updated.transform.position = Snap(updated.transform.position);
    }

    internal void Sample()
    {
        if (!arrived)
        {
            body.transform.position = Snap(Vector3.Lerp(start, finish, walk));
            // Thân vật lý đang tạm ngừng nên kiểm tra vùng đích bằng tọa độ chân nhân vật.
            if (walk >= 0.999f && plaza.OverlapPoint(body.transform.position))
            {
                arrived = true;
                animationDriver.SetMovement(Vector2.zero);
                animationDriver.SetFacingDirection(villagers[0].mark.position - finish);
                foreach (var person in villagers)
                    person.actor.PoseForCutscene(finish - person.mark.position, false);
            }
        }
        var leader = villagers[0];
        leader.actor.transform.position = Snap(Vector3.Lerp(leader.mark.position, handover.position, approach));
        if (arrived)
            leader.actor.PoseForCutscene(finish - leader.actor.transform.position, approach != previousApproach);
        previousApproach = approach;
    }

    internal void Restore(bool completed)
    {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(SnapCamera);
        foreach (var person in villagers) person.Restore();
        if (!body) return;
        Vector3 target = completed ? finish : originalPosition;
        Vector3 delta = target - body.transform.position;
        body.transform.position = target;
        body.position = target;
        if (!completed)
        {
            CinemachineCore.OnTargetObjectWarped(body.transform, delta);
            animationDriver.SetFacingDirection(originalFacing);
        }
        body.simulated = true;
        movement.enabled = movementEnabled;
        animationDriver.SetMovement(Vector2.zero);
    }
}
