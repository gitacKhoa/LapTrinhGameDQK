using System;
using System.IO;
using Core;
using UnityEngine;

// Điểm nối giữa dữ liệu trên đĩa và các component của một Player trong scene hiện tại.
[DisallowMultipleComponent, DefaultExecutionOrder(-70)]
public sealed class GameSession : MonoBehaviour
{
    private PlayerInventory inventory;
    private PlayerWallet wallet;
    private PlayerJournal journal;
    private PlayerData vitals;
    private PlayerAnimationController animations;
    private Rigidbody2D body;
    private TimeManager clock;
    private GameSaveStore store;
    private bool savePending;

    public string PlayerName { get; private set; }
    public string FarmName { get; private set; }
    public bool Started => PlayerName != null;
    public bool HasSave => store.Exists;
    public event Action<string> Notice;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        wallet = GetComponent<PlayerWallet>();
        journal = GetComponent<PlayerJournal>();
        vitals = GetComponent<PlayerData>();
        animations = GetComponent<PlayerAnimationController>();
        body = GetComponent<Rigidbody2D>();
        store = new GameSaveStore(Path.Combine(Application.persistentDataPath, "Saves",
            gameObject.scene.name + ".json"));
        GameOptions.Apply();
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
        if (!savePending || !inventory.Model.Cursor.IsEmpty) return;
        savePending = false;
        bool saved = Save();
        Notice?.Invoke(saved ? "Đã lưu đầu ngày." : "Không thể tự lưu. Hãy thử lưu lại trong menu.");
    }

    public bool StartNew(string player, string farm)
    {
        if (Started || !GameSnapshot.ValidName(player) || !GameSnapshot.ValidName(farm)) return false;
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
            data.player.IsValid(catalog, journal) && data.farm.IsValid(gameObject.scene, catalog);
    }

    public bool Save()
    {
        if (!Started || clock == null || !inventory.Model.Cursor.IsEmpty) return false;
        try
        {
            var data = new GameSnapshot
            {
                version = GameSnapshot.CurrentVersion, scene = gameObject.scene.name,
                playerName = PlayerName, farmName = FarmName,
                position = transform.position, facing = animations.FacingDirection,
                health = vitals.CurrentHealth, stamina = vitals.CurrentStamina,
                day = clock.Day, hour = clock.Hour, minute = clock.Minute, minuteProgress = clock.MinuteProgress,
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
        var data = store.Read(Valid, out fromBackup);
        if (data == null) return false;

        var catalog = InventoryCatalog.Instance;
        data.farm.Restore(gameObject.scene, catalog);
        data.player.Restore(catalog, inventory, wallet, journal);
        vitals.RestoreVitals(data.health, data.stamina);
        body.linearVelocity = Vector2.zero;
        transform.position = data.position;
        body.position = data.position;
        animations.SetFacingDirection(data.facing);
        clock.RestoreTime(data.day, data.hour, data.minute, data.minuteProgress);
        PlayerName = data.playerName;
        FarmName = data.farmName;
        return true;
    }
}
