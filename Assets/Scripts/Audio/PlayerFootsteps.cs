using UnityEngine;
using UnityEngine.Tilemaps;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController), typeof(PlayerInteraction), typeof(Rigidbody2D))]
public sealed class PlayerFootsteps : MonoBehaviour
{
    [SerializeField] private AudioClip dirtStep;
    [SerializeField] private AudioClip grassStep;
    [SerializeField, Tooltip("Các Tile/Rule Tile tạo mặt cỏ. Đất đã cuốc luôn phát tiếng bước trên đất.")]
    private TileBase[] grassTiles = {};
    [SerializeField, Min(0.01f), Tooltip("Quãng đường giữa hai bước chân, tính theo đơn vị thế giới.")]
    private float stepDistance = 1.15f;
    [SerializeField, Min(0.01f), Tooltip("Bỏ qua dịch chuyển lớn hơn khoảng này trong một khung hình.")]
    private float teleportDistance = 1f;
    [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

    private PlayerController player;
    private PlayerInteraction interaction;
    private Rigidbody2D body;
    private AudioSource steps;
    private Vector2 previousPosition;
    private float distance;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        interaction = GetComponent<PlayerInteraction>();
        body = GetComponent<Rigidbody2D>();
        steps = gameObject.AddComponent<AudioSource>();
        steps.playOnAwake = false;
        steps.spatialBlend = 0f;
        steps.dopplerLevel = 0f;
    }

    private void OnEnable()
    {
        previousPosition = body.position;
        distance = 0f;
    }

    private void OnDisable()
    {
        if (steps != null) steps.Stop();
    }

    private void LateUpdate()
    {
        Vector2 position = body.position;
        Vector2 delta = position - previousPosition;
        previousPosition = position;
        if (!player.isActiveAndEnabled || !player.IsMoving || Time.timeScale == 0f ||
            delta.sqrMagnitude > teleportDistance * teleportDistance)
        {
            distance = 0f;
            if (steps.isPlaying) steps.Stop();
            return;
        }

        // Chỉ cộng quãng đường thân vật lý thực sự đi được, không đếm lực đẩy ngược khi va chạm.
        if (Vector2.Dot(delta, player.MoveInput) <= 0f) return;
        distance += delta.magnitude;
        if (distance < stepDistance) return;
        distance %= stepDistance;

        var grid = interaction.BoundGrid;
        var clip = grid != null && grid.HasSurfaceTile(position, grassTiles) ? grassStep : dirtStep;
        if (clip == null || volume <= 0f) return;
        steps.clip = clip;
        steps.volume = volume;
        steps.Play();
    }
}
