using System;
using System.IO;
using Core;
using UnityEngine;

// Điểm nối giữa dữ liệu trên đĩa và các component của một Player trong scene hiện tại.
[DisallowMultipleComponent, DefaultExecutionOrder(-70)]
public sealed class GameSession : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField, Range(1, GameSnapshot.NameLimit)] private int profileNameLimit = GameSnapshot.NameLimit;
    [SerializeField, Range(0f, 1f)] private float defaultVolume = 1f;
    [SerializeField] private bool defaultAutoSave = true;

    internal int ProfileNameLimit => profileNameLimit;
    internal bool CanUseName(string value) => GameSnapshot.ValidName(value) && value.Length <= profileNameLimit;

    private PlayerInventory inventory;
    private PlayerWallet wallet;
    private PlayerJournal journal;
    private PlayerData vitals;
    private PlayerAnimationController animations;
    private Rigidbody2D body;
    private TimeManager clock;
    private GameSaveStore store;
    private bool savePending;
#if UNITY_EDITOR
    internal bool PreviewingEnding { get; set; }
#endif

    public string PlayerName { get; private set; }
    public string FarmName { get; private set; }
    public bool Started => PlayerName != null;
    public bool HasSave => store.Exists;
    public event Action<string> Notice;

    private void Awake()
    {
        inventory = player.GetComponent<PlayerInventory>();
        wallet = player.GetComponent<PlayerWallet>();
        journal = player.GetComponent<PlayerJournal>();
        vitals = player.GetComponent<PlayerData>();
        animations = player.GetComponent<PlayerAnimationController>();
        body = player.GetComponent<Rigidbody2D>();
        store = new GameSaveStore(Path.Combine(Application.persistentDataPath, "Saves",
            gameObject.scene.name + ".json"));
        GameOptions.Initialize(defaultVolume, defaultAutoSave);
    }

    private void Start()
    {
        clock = TimeManager.Instance;
        if (clock != null) clock.OnDayStarted += NewDay;
    }

    private void OnDestroy()
    {
        if (clock != null) clock.OnDayStarted -= NewDay;
    }

    private void NewDay(int day)
    {
        if (Started && GameOptions.AutoSave) savePending = true;
    }

    // Chờ người chơi cất chồng đồ đang cầm; không làm rơi hay nhân đôi đồ để lưu.
    private void LateUpdate()
    {
#if UNITY_EDITOR
        // Giữ yêu cầu lưu đầu ngày đến khi người chơi trở lại vị trí thật.
        if (PreviewingEnding) return;
#endif
        if (!savePending || !inventory.Model.Cursor.IsEmpty) return;
        savePending = false;
        bool saved = Save();
        Notice?.Invoke(saved ? "Đã lưu đầu ngày." : "Không thể tự lưu. Hãy thử lưu lại trong menu.");
    }

    public bool StartNew(string player, string farm)
    {
        if (Started || !CanUseName(player) || !CanUseName(farm)) return false;
        PlayerName = player.Trim();
        FarmName = farm.Trim();
        if (Save()) return true;
        PlayerName = FarmName = null;
        return false;
    }

    private bool Valid(GameSnapshot data)
    {
        var catalog = InventoryCatalog.Instance;
        return data.ValidHeader(gameObject.scene.name, vitals.MaxHealth, vitals.MaxStamina) &&
            data.player.IsValid(catalog, journal) && data.farm.IsValid(gameObject.scene, catalog, data.day);
    }

    // Chỉ điều chỉnh bản đọc trong bộ nhớ nếu Inspector đã giảm giới hạn kể từ lần lưu trước.
    private bool ValidForLoad(GameSnapshot data)
    {
        if (!float.IsFinite(data.health) || !float.IsFinite(data.stamina)) return false;
        data.health = Mathf.Min(data.health, vitals.MaxHealth);
        data.stamina = Mathf.Min(data.stamina, vitals.MaxStamina);
        return Valid(data);
    }

    public bool Save()
    {
#if UNITY_EDITOR
        if (PreviewingEnding) return false;
#endif
        if (!Started || clock == null || !inventory.Model.Cursor.IsEmpty) return false;
        try
        {
            var data = new GameSnapshot
            {
                version = GameSnapshot.CurrentVersion, scene = gameObject.scene.name,
                playerName = PlayerName, farmName = FarmName,
                position = player.transform.position, facing = animations.FacingDirection,
                health = vitals.CurrentHealth, stamina = vitals.CurrentStamina,
                day = clock.Day, hour = clock.Hour, minute = clock.Minute, minuteProgress = clock.MinuteProgress,
                weather = clock.Weather.Current,
                player = PlayerSnapshot.Capture(inventory, wallet, journal),
                farm = FarmSnapshot.Capture(gameObject.scene)
            };
            if (!Valid(data)) return false;
            store.Write(data);
            savePending = false;
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                   ex is NotSupportedException || ex is InvalidOperationException)
        {
            Debug.LogWarning($"Không thể lưu: {ex.Message}", this);
            return false;
        }
    }

    // Chỉ nạp từ màn hình đầu, sau khi tất cả Awake/Start của bản đồ đã chạy.
    public bool Continue(out bool fromBackup)
    {
        fromBackup = false;
        if (Started || clock == null || !inventory.Model.Cursor.IsEmpty) return false;
        var data = store.Read(ValidForLoad, out fromBackup);
        if (data == null) return false;

        var catalog = InventoryCatalog.Instance;
        data.farm.Restore(gameObject.scene, catalog);
        data.player.Restore(catalog, inventory, wallet, journal);
        vitals.RestoreVitals(data.health, data.stamina);
        body.linearVelocity = Vector2.zero;
        player.transform.position = data.position;
        body.position = data.position;
        animations.SetFacingDirection(data.facing);
        clock.RestoreTime(data.day, data.hour, data.minute, data.minuteProgress, data.weather);
        PlayerName = data.playerName;
        FarmName = data.farmName;
        return true;
    }
}
