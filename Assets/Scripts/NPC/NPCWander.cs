// Điều khiển NPC và vật nuôi đi lang thang: nghỉ, chọn điểm ngẫu nhiên quanh vị trí ban đầu rồi di chuyển và
// đổi animation theo hướng.

using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class NPCWander : MonoBehaviour
{
    public enum Anim { Idle, Walk, Eat }
    public enum Dir { Down, Up, Left, Right }

    [Header("Wander Settings")]
    [SerializeField, Min(0)] private float moveSpeed = 2f;
    [SerializeField, Min(0)] private float wanderRadius = 3f;
    [SerializeField, Min(0)] private float minIdleTime = 2f;
    [SerializeField, Min(0)] private float maxIdleTime = 5f;
    [SerializeField, Min(0)] private float stopDistance = 0.2f;
    [SerializeField, Min(0.01f), Tooltip("Số giây tối đa đi tới một đích trước khi đổi đích nếu bị kẹt.")]
    private float maxTravelTime = 5f;

    [Header("Di chuyển trong chuồng")]
    [SerializeField, Min(0)] private float penRadius = 0.14f;
    [SerializeField, Min(0)] private float penStopDistance = 0.05f;
    [SerializeField, Min(0)] private float penSpeedMultiplier = 0.25f;

    [Header("Animator")]
    [SerializeField] private string animParameter = "Anim";
    [SerializeField] private string directionParameter = "Dir";
    [SerializeField] private Dir facing = Dir.Down;

    private Rigidbody2D rb;
    private Animator anim;
    private Vector2 startPosition;
    private Vector2 targetPosition;
    private bool talking;
    private bool inPen;

    private void OnValidate() => maxIdleTime = Mathf.Max(minIdleTime, maxIdleTime);

    internal void Relocate(Vector3 position, bool captured)
    {
        StopAllCoroutines();
        inPen = captured;
        talking = false;
        transform.position = position;
        rb.position = startPosition = position;
        if (didStart && isActiveAndEnabled) StartCoroutine(WanderRoutine());
    }

    public void SetTalking(bool value)
    {
        talking = value;
        if (!value) return;
        rb.linearVelocity = Vector2.zero;
        ApplyAnimation(Vector2.zero);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        startPosition = transform.position;
        StartCoroutine(WanderRoutine());
    }

    // Tắt GameObject sẽ dừng coroutine. Khi trở lại, giữ nguyên tâm đi lại của ngày đầu.
    private void OnEnable()
    {
        if (didStart) StartCoroutine(WanderRoutine());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    IEnumerator WanderRoutine()
    {
        while (true)
        {
            // --- GIAI ĐOẠN 1: ĐỨNG YÊN (IDLE) ---
            rb.linearVelocity = Vector2.zero;
            ApplyAnimation(Vector2.zero);

            float idleDuration = Random.Range(minIdleTime, maxIdleTime);
            yield return new WaitForSeconds(idleDuration);

            // --- GIAI ĐOẠN 2: CHỌN ĐIỂM ĐẾN MỚI ---
            Vector2 randomOffset = Random.insideUnitCircle * (inPen ? penRadius : wanderRadius);
            targetPosition = startPosition + randomOffset;

            // --- GIAI ĐOẠN 3: DI CHUYỂN ĐẾN ĐÍCH ---
            float timer = 0f;
            float tolerance = inPen ? penStopDistance : stopDistance;
            while (Vector2.Distance(transform.position, targetPosition) > tolerance && timer < maxTravelTime)
            {
                // Tạm ngừng cả bước đi và bộ đếm timeout khi khách đang xem hàng.
                if (talking)
                {
                    yield return null;
                    continue;
                }
                timer += Time.deltaTime;
                Vector2 direction = (targetPosition - (Vector2)transform.position).normalized;

                // Di chuyển vật lý
                rb.linearVelocity = direction * (inPen ? moveSpeed * penSpeedMultiplier : moveSpeed);

                if (direction != Vector2.zero)
                {
                    UpdateFacingDirection(direction);
                }

                ApplyAnimation(direction);
                yield return null;
            }
        }
    }

    internal void PoseForCutscene(Vector2 direction, bool walking)
    {
        UpdateFacingDirection(direction);
        ApplyAnimation(walking ? direction : Vector2.zero);
    }

    void UpdateFacingDirection(Vector2 move)
    {
        // Dùng độ chênh lệch rõ ràng hơn để tránh bị đổi hướng ngẫu nhiên khi đi chéo nhẹ
        if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
        {
            facing = move.x < 0 ? Dir.Left : Dir.Right;
        }
        else
        {
            facing = move.y < 0 ? Dir.Down : Dir.Up;
        }
    }

    void ApplyAnimation(Vector2 move)
    {
        bool isMoving = move != Vector2.zero;
        int animIndex = isMoving ? (int)Anim.Walk : (int)Anim.Idle;

        if (anim != null)
        {
            anim.SetInteger(animParameter, animIndex);
            anim.SetFloat(directionParameter, (float)facing);
        }
    }
}
