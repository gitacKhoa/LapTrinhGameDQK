using UnityEngine;
using UnityEngine.SceneManagement;

// Kênh cá nhân theo Player. Các điểm phát ngoài thế giới đứng yên đến hết clip,
// kể cả khi đá, cây hay vật phẩm đã biến mất sau khung hình tác động.
[DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
[RequireComponent(typeof(PlayerInventory), typeof(PlayerHome), typeof(PlayerHusbandry))]
public sealed class PlayerAudio : MonoBehaviour
{
    [SerializeField] private FarmSounds sounds;
    [Header("Âm thanh tại điểm tác động")]
    [SerializeField, Range(2, 16)] private int worldVoiceCount = 8;
    [SerializeField, Min(0.1f)] private float minDistance = 2f;
    [SerializeField, Min(0.2f)] private float maxDistance = 16f;
    [SerializeField, Min(0f)] private float pickupCooldown = 0.1f;

    private PlayerInventory inventory;
    private PlayerHome home;
    private PlayerHusbandry husbandry;
    private AudioSource body, ui, interior;
    private Transform worldRoot;
    private AudioSource[] voices;
    private int nextVoice;
    private float nextPickup;

    private void OnValidate() => maxDistance = Mathf.Max(minDistance + 0.1f, maxDistance);

    private void Awake()
    {
        if (sounds == null)
        {
            Debug.LogError("PlayerAudio: chưa gán Farm Sounds.", this);
            enabled = false;
            return;
        }

        inventory = GetComponent<PlayerInventory>();
        home = GetComponent<PlayerHome>();
        husbandry = GetComponent<PlayerHusbandry>();
        body = CreateChannel("Player SFX", transform);
        ui = CreateChannel("UI SFX", transform);
        interior = CreateChannel("Home SFX", transform);
        worldRoot = new GameObject("World SFX").transform;
        SceneManager.MoveGameObjectToScene(worldRoot.gameObject, gameObject.scene);
        voices = new AudioSource[worldVoiceCount];
        for (int i = 0; i < voices.Length; i++)
        {
            var source = CreateChannel($"Point {i + 1}", worldRoot);
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            voices[i] = source;
        }
    }

    internal static AudioSource CreateChannel(string label, Transform parent)
    {
        var channel = new GameObject(label);
        channel.transform.SetParent(parent, false);
        var source = channel.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        return source;
    }

    private void OnEnable()
    {
        if (voices == null) return;
        inventory.VisibilityChanged += BagChanged;
        inventory.FoodConsumed += Eat;
        inventory.ItemCollected += Pickup;
        home.CraftCompleted += Craft;
        home.Slept += Sleep;
        husbandry.PenRepaired += Repair;
    }

    private void OnDisable()
    {
        if (voices == null) return;
        inventory.VisibilityChanged -= BagChanged;
        inventory.FoodConsumed -= Eat;
        inventory.ItemCollected -= Pickup;
        home.CraftCompleted -= Craft;
        home.Slept -= Sleep;
        husbandry.PenRepaired -= Repair;
        if (body != null) body.Stop();
        if (ui != null) ui.Stop();
        if (interior != null) interior.Stop();
        foreach (var voice in voices)
            if (voice != null) voice.Stop();
    }

    private void OnDestroy()
    {
        if (worldRoot != null) Destroy(worldRoot.gameObject);
    }

    private void BagChanged()
    {
        if (inventory.IsOpen) sounds.inventoryOpen.Play(ui);
    }

    private void Eat() => sounds.eat.Play(body);
    private void Craft() => sounds.craft.Play(interior);
    private void Sleep() => sounds.sleep.Play(interior);
    private void Repair(Vector3 position) => PlayAt(WorldSound.BarnRestored, position);
    private void Pickup(Vector3 position)
    {
        if (Time.unscaledTime < nextPickup) return;
        nextPickup = Time.unscaledTime + pickupCooldown;
        PlayAt(WorldSound.Pickup, position);
    }

    internal void TurnPage()
    {
        if (isActiveAndEnabled && ui != null) sounds.journalTurn.Play(ui);
    }

    internal void Swing()
    {
        if (isActiveAndEnabled && body != null) sounds.swing.Play(body);
    }

    internal void PlayAt(WorldSound sound, Vector3 position)
    {
        if (!isActiveAndEnabled || voices == null ||
            (position - transform.position).sqrMagnitude >= maxDistance * maxDistance) return;
        var effect = sounds.At(sound);
        if (!effect.Audible) return;

        // Ưu tiên nguồn đang rảnh; khi đủ tải chỉ thay thế một âm cũ.
        for (int i = 0; i < voices.Length; i++)
        {
            int index = (nextVoice + i) % voices.Length;
            if (voices[index].isPlaying) continue;
            nextVoice = index;
            break;
        }
        var voice = voices[nextVoice];
        nextVoice = (nextVoice + 1) % voices.Length;
        voice.transform.position = position;
        effect.Play(voice);
    }
}
