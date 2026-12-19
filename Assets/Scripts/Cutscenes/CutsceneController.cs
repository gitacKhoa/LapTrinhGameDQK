using Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UIElements;

[DisallowMultipleComponent, RequireComponent(typeof(PlayableDirector), typeof(BoxCollider2D))]
[RequireComponent(typeof(CutsceneSignalReceiver), typeof(CutsceneStaging))]
public sealed class CutsceneController : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private GameSession session;
    [SerializeField] private PlayerMenus menus;
    [SerializeField] private UIDocument document;
    [SerializeField] private Canvas clockHud;

    private PlayableDirector director;
    private BoxCollider2D entrance;
    private CutsceneSignalReceiver signals;
    private CutsceneStaging stage;
    private PlayerJournal journal;
    private PlayerInventory inventory;
    private CutsceneDialogueView view;
    private TimeManager clock;
    private bool wasPaused, clockVisible, waiting, fullWarning;
    private int dialogueFrame;
    internal bool Running => view != null;

#if UNITY_EDITOR
    private Button previewButton;

    private void OnEnable()
    {
        var hud = document.rootVisualElement?.Q("account-hud");
        if (hud == null) return;
        previewButton = new Button(PreviewEnding)
        {
            name = "preview-ending",
            tooltip = "Chỉ xem thử trong Editor. Không nhận quà hay lưu tiến độ.",
            style = { height = 48, marginTop = 5 }
        };
        previewButton.AddToClassList("farm-button");
        previewButton.AddToClassList("green");
        previewButton.Add(new Image
        {
            sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/icon_play.png"),
            pickingMode = PickingMode.Ignore,
            style = { width = 24, height = 24, marginRight = 6 }
        });
        previewButton.Add(new Label("Xem trước kết game") { pickingMode = PickingMode.Ignore });
        hud.Add(previewButton);
    }

    private void PreviewEnding() => Begin(true);
#endif

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();
        entrance = GetComponent<BoxCollider2D>();
        signals = GetComponent<CutsceneSignalReceiver>();
        stage = GetComponent<CutsceneStaging>();
        if (player == null || session == null || menus == null || document == null ||
            !entrance.isTrigger || director.playableAsset == null ||
            director.playOnAwake || director.extrapolationMode != DirectorWrapMode.None)
        {
            Debug.LogError("Kiểm tra Player, HUD, vùng kích hoạt và Timeline (Play On Awake tắt, Wrap None).", this);
            enabled = false;
            return;
        }
        journal = player.GetComponent<PlayerJournal>();
        inventory = player.GetComponent<PlayerInventory>();
    }

    private void TryBegin()
    {
        if (!session.Started || journal.HasWatchedGrandpaCutscene) return;
        // OnTriggerStay2D không chạy khi Rigidbody2D ngủ trong lúc người chơi dọn túi.
        if (!entrance.OverlapPoint(player.transform.position))
        {
            fullWarning = false;
            return;
        }
        if (journal.AllQuestsComplete && !inventory.BlocksGameplay) Begin(false);
    }

    private void Begin(bool preview)
    {
        if (Running || !session.Started || !player.isActiveAndEnabled || player.IsBusy ||
            !menus.isActiveAndEnabled || !director.isActiveAndEnabled || Time.timeScale <= 0) return;

        var overlay = document.rootVisualElement?.Q("cutscene");
        if (overlay == null || !signals.Ready || !stage.Ready)
        {
            Debug.LogError("Thiếu giao diện, nhân vật, camera hoặc quà trong danh mục. Kiểm tra cutscene.", this);
            enabled = false;
            return;
        }
        if (!preview && !inventory.Model.CanAdd(signals.Gift, signals.Count))
        {
            if (!fullWarning) inventory.Notify("Hãy dọn chỗ trong túi để nhận quà của ông.");
            fullWarning = true;
            return;
        }

#if UNITY_EDITOR
        session.PreviewingEnding = preview;
#endif
        clock = TimeManager.Instance;
        wasPaused = clock != null && clock.IsPaused;
        clock?.SetPaused(true);
        clockVisible = clockHud != null && clockHud.enabled;
        if (clockHud != null) clockHud.enabled = false;
        view = new CutsceneDialogueView(overlay);
        menus.SetCutscene(true);
        player.enabled = false;
        stage.Begin(player, preview ? entrance.transform.position : player.transform.position);
        director.stopped += OnStopped;
        director.time = 0;
        director.Play();
    }

    internal void Speak(string speaker, string text)
    {
        if (!Running || waiting) return;
        waiting = true;
        dialogueFrame = Time.frameCount;
        director.Pause();
        view.Show(speaker.Replace("{player}", session.PlayerName),
            text.Replace("{player}", session.PlayerName).Replace("{farm}", session.FarmName)
            .Replace("{gift}", signals.Gift.displayName).Replace("{count}", signals.Count.ToString()));
    }

    private void Update()
    {
        if (!Running)
        {
            TryBegin();
            return;
        }
        if (!director.isActiveAndEnabled || !menus.isActiveAndEnabled || !document.isActiveAndEnabled)
        {
            End();
            return;
        }
        if (!waiting || dialogueFrame == Time.frameCount) return;
        if (Keyboard.current?.spaceKey.wasPressedThisFrame != true &&
            Mouse.current?.leftButton.wasPressedThisFrame != true) return;
        waiting = false;
        view.HideLine();
        director.Resume();
    }

    private void LateUpdate()
    {
        if (!Running) return;
        stage.Sample();
        view.SetLighting(stage.Bars, stage.Shade);
    }

    internal bool GiveGift()
    {
        if (!Running) return false;
#if UNITY_EDITOR
        // Cho phép Signal phát icon, hạt sáng và âm thanh mà không giao dịch với túi đồ.
        if (session.PreviewingEnding) return true;
#endif
        if (journal.HasWatchedGrandpaCutscene) return false;
        if (journal.TryReceiveGrandpaGift(inventory.Model, signals.Gift, signals.Count)) return true;
        Debug.LogWarning("Chưa thể trao quà. Hãy kiểm tra túi đồ và quay lại đường vào làng.", this);
        return false;
    }

    private void OnStopped(PlayableDirector _) => End(true);
    private void OnDisable()
    {
#if UNITY_EDITOR
        if (previewButton != null)
        {
            previewButton.clicked -= PreviewEnding;
            previewButton.RemoveFromHierarchy();
            previewButton = null;
        }
#endif
        End();
    }

    private void End(bool stopped = false)
    {
        if (!Running) return;
        director.stopped -= OnStopped;
        if (!stopped && director != null) director.Stop();
        waiting = false;
        view.Close();
        view = null;
        signals.ClearGift();
        bool received = journal != null && journal.HasWatchedGrandpaCutscene;
#if UNITY_EDITOR
        if (session != null && session.PreviewingEnding)
        {
            received = false;
            session.PreviewingEnding = false;
        }
#endif
        stage.Restore(received);
        if (clock != null) clock.SetPaused(wasPaused);
        if (clockHud != null) clockHud.enabled = clockVisible;
        if (menus != null) menus.SetCutscene(false);
        if (player != null) player.enabled = true;
        if (received && session != null && session.isActiveAndEnabled && GameOptions.AutoSave && !session.Save())
            inventory.Notify("Đã nhận quà nhưng chưa thể lưu. Hãy lưu lại trong menu.");
    }
}
