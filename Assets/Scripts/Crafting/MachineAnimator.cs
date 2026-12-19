// Chọn sprite để hiển thị trạng thái máy đang nghỉ, đang chạy hoặc đã sẵn sàng nhận sản phẩm.

using UnityEngine;

/// Đổi sprite theo trạng thái máy (idle / working / ready). Không cần Animator.
/// Gán theo thứ tự: nghỉ, một hoặc nhiều khung làm việc, sẵn sàng.
[RequireComponent(typeof(SpriteRenderer))]
public class MachineAnimator : MonoBehaviour
{
    public enum State { Idle, Working, Ready }
    public Sprite[] frames = new Sprite[4];
    [Min(0f)] public float workFps = 4f;
    public State state = State.Idle;
    SpriteRenderer sr;

    void Awake() => sr = GetComponent<SpriteRenderer>();
    void Update()
    {
        if (frames == null || frames.Length < 3 || frames[0] == null) return;
        int workingFrames = frames.Length - 2;
        sr.sprite = state switch
        {
            State.Working => frames[1 + (int)(Time.time * workFps) % workingFrames],
            State.Ready => frames[frames.Length - 1],
            _ => frames[0]
        };
    }
}
