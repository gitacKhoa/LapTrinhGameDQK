using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Video;

// UI của scene dùng chung UIDocument với túi đồ của người chơi.
[DisallowMultipleComponent, DefaultExecutionOrder(-60)]
public sealed class PlayerMenus : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private PlayerTrade trade;
    [SerializeField] private PlayerJournal journal;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerAnimationController animations;
    [SerializeField] private MenuText copy;
    [SerializeField] private Key journalKey;
    [SerializeField] private Key mapKey = Key.M;
    [SerializeField] private MapView.Settings mapSettings = new();
    [SerializeField] private Key backKey = Key.Escape;
    [SerializeField] private Key previousPageKey = Key.LeftArrow;
    [SerializeField] private Key nextPageKey = Key.RightArrow;
    [SerializeField] private GameSession session;
    [SerializeField] private VideoClip openingCredits;
    [SerializeField, Min(0.1f)] private float firstFrameTimeoutSeconds = 10f;
    [SerializeField] private PlayerHome home;

    private VisualElement hud, alert, screen;
    private Label coins;
    private VisualElement rewardNotice;
    private Label rewardMessage;
    private IVisualElementScheduledItem hideReward;
    private const int RewardNoticeMilliseconds = 2500;
    private Button openBook, openMap, pause;
    private MapView map;
    private PlayerInteraction interaction;
    private DialogueView dialogue;
    private SmithView smith;
    private TradeView shop;
    private PlayerHusbandry husbandry;
    private HusbandryView penView;
    private JournalView book;
    private SessionView sessionView;
    private GameMusic music;
    private PlayerData vitals;
    private VitalsView vitalsView;
    private int closedFrame = -1;
    internal bool InCutscene { get; private set; }

    internal void SetCutscene(bool active)
    {
        InCutscene = active;
        if (music != null) music.Play(active);
        if (!active) closedFrame = Time.frameCount;
        if (screen != null) screen.EnableInClassList("is-hidden", active);
    }

    // Giữ cả frame đóng UI: cú nhấp / Enter / Escape này không được gửi xuống thế giới.
    public bool BlocksGameplay => isActiveAndEnabled &&
        (InCutscene || smith?.IsOpen == true || home.IsOpen || trade.IsOpen || book?.IsOpen == true || sessionView?.IsOpen == true ||
         penView?.IsOpen == true || map?.IsOpen == true || dialogue?.IsOpen == true ||
         closedFrame == Time.frameCount);

    public bool BlocksPointer(Vector2 position)
    {
        if (BlocksGameplay) return true;
        if (hud?.panel == null) return false;
        position.y = Screen.height - position.y;
        return hud.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(hud.panel, position));
    }

    private void OnEnable()
    {
        var root = document.rootVisualElement;
        screen = root.Q("farm-screen");
        hud = root.Q("account-hud");
        coins = hud.Q<Label>("balance");
        rewardNotice = root.Q("reward-notice");
        rewardMessage = rewardNotice.Q<Label>("reward-message");
        alert = hud.Q("journal-alert");
        openBook = hud.Q<Button>("journal-open");
        openMap = hud.Q<Button>("map-open");
        openMap.Q<Label>("map-key").text = mapKey.ToString();
        map = new MapView(root.Q("map-screen"), mapSettings, CloseMap);
        root.Q<Label>("map-help").text = $"{mapKey} / {backKey} để đóng";
        openMap.clicked += OpenMap;
        pause = hud.Q<Button>("pause-open");
        pause.tooltip = $"Tạm dừng ({backKey})";
        hud.Q<Label>("fatigue-message").text = $"Sắp kiệt sức! Ăn/uống ({inventory.FoodKeyLabel}) hoặc về nhà ngủ.";
        hud.Q<Label>("book-key").text = journalKey.ToString();
        hud.Q<Label>("book-name").text = journal.Definition.title;
        shop = new TradeView(root.Q("trade-screen"), trade, inventory.Model, wallet, copy);
        smith = new SmithView(root.Q("smith-screen"), inventory.GetComponent<PlayerToolController>(), wallet, CloseSmith);
        dialogue = new DialogueView(root.Q("dialogue-screen"), CloseDialogue);
        interaction = inventory.GetComponent<PlayerInteraction>();
        interaction.DialogueRequested += OpenDialogue;
        interaction.SmithRequested += OpenSmith;
        husbandry = inventory.GetComponent<PlayerHusbandry>();
        penView = new HusbandryView(root.Q("husbandry-screen"), husbandry);
        husbandry.Changed += HusbandryChanged;
        penView.Refresh();
        inventory.TryGetComponent<PlayerAudio>(out var sounds);
        book = new JournalView(root.Q("journal-screen"), journal, copy, CloseBook,
            sounds != null ? sounds.TurnPage : null);
        inventory.TryGetComponent(out music);
        sessionView = new SessionView(root.Q("session-screen"), session, openingCredits, firstFrameTimeoutSeconds, Resume, music);
        vitals = inventory.GetComponent<PlayerData>();
        vitalsView = new VitalsView(screen);
        vitals.HealthChanged += vitalsView.ShowHealth;
        vitals.StaminaChanged += StaminaChanged;
        vitalsView.ShowHealth(vitals.CurrentHealth, vitals.MaxHealth);
        StaminaChanged(vitals.CurrentStamina, vitals.MaxStamina);
        if (!session.Started) sessionView.Open();
        session.Notice += inventory.Notify;
        pause.clicked += Pause;
        openBook.clicked += ToggleBook;
        trade.VendorChanged += VendorChanged;
        journal.Changed += JournalChanged;
        journal.Rewarded += ShowReward;
        wallet.Changed += BalanceChanged;
        inventory.Model.Changed += shop.Refresh;
        inventory.VisibilityChanged += RefreshOverlays;
        home.VisibilityChanged += HomeChanged;
        BalanceChanged();
        VendorChanged();
    }

    private void OnDisable()
    {
        if (shop == null) return;
        interaction.DialogueRequested -= OpenDialogue;
        interaction.SmithRequested -= OpenSmith;
        dialogue.Dispose();
        smith.Dispose();
        inventory.Model.Changed -= shop.Refresh;
        inventory.VisibilityChanged -= RefreshOverlays;
        home.VisibilityChanged -= HomeChanged;
        husbandry.Changed -= HusbandryChanged;
        husbandry.Close();
        penView.Dispose();
        wallet.Changed -= BalanceChanged;
        journal.Changed -= JournalChanged;
        journal.Rewarded -= ShowReward;
        hideReward?.Pause();
        hideReward = null;
        rewardNotice.AddToClassList("is-hidden");
        trade.VendorChanged -= VendorChanged;
        openBook.clicked -= ToggleBook;
        openMap.clicked -= OpenMap;
        pause.clicked -= Pause;
        session.Notice -= inventory.Notify;
        vitals.HealthChanged -= vitalsView.ShowHealth;
        vitals.StaminaChanged -= StaminaChanged;
        trade.Close();
        shop.Dispose();
        book.Dispose();
        map.Dispose();
        sessionView.Dispose();
        RefreshOverlays();
        shop = null;
        penView = null;
        book = null;
        map = null;
        sessionView = null;
        vitalsView = null;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (InCutscene || keys == null || inventory.IsOpen) return;
        bool back = backKey != Key.None && keys[backKey].wasPressedThisFrame;
        if (smith.IsOpen)
        {
            if (back) CloseSmith();
            return;
        }
        if (dialogue.IsOpen)
        {
            if (back) CloseDialogue();
            return;
        }
        bool toggleMap = mapKey != Key.None && keys[mapKey].wasPressedThisFrame;
        if (map.IsOpen)
        {
            if (back || toggleMap) CloseMap();
            return;
        }
        if (penView.IsOpen)
        {
            if (back) husbandry.Close();
            return;
        }
        if (home.IsOpen)
        {
            if (back) home.Back();
            return;
        }
        if (sessionView.IsOpen)
        {
            if (back) sessionView.Back();
            return;
        }
        // Không mở sổ hay trình đơn tạm dừng cho tới khi nhân vật ngủ lại.
        if (vitals.IsExhausted) return;
        if (back)
        {
            if (trade.IsOpen) trade.Close();
            else if (book.IsOpen) CloseBook();
            else Pause();
        }
        else if (toggleMap) OpenMap();
        else if (journalKey != Key.None && keys[journalKey].wasPressedThisFrame) ToggleBook();
        else if (book.IsOpen)
        {
            if (previousPageKey != Key.None && keys[previousPageKey].wasPressedThisFrame) book.Turn(-1);
            if (nextPageKey != Key.None && keys[nextPageKey].wasPressedThisFrame) book.Turn(1);
        }
    }

    private void OpenSmith(ToolSmith npc)
    {
        if (!isActiveAndEnabled || inventory.BlocksGameplay || !session.Started) return;
        animations.CancelPendingImpact();
        smith.Open(npc, inventory.SelectedStack.Item);
        RefreshOverlays();
    }

    private void CloseSmith()
    {
        smith.Close();
        closedFrame = Time.frameCount;
        RefreshOverlays();
    }

    private void OpenDialogue(NpcDialogue speaker)
    {
        if (inventory.BlocksGameplay || !session.Started) return;
        dialogue.Open(speaker, session.PlayerName);
        RefreshOverlays();
    }

    private void CloseDialogue()
    {
        dialogue.Close();
        closedFrame = Time.frameCount;
        RefreshOverlays();
    }

    private void OpenMap()
    {
        if (inventory.IsOpen || BlocksGameplay || vitals.IsExhausted) return;
        if (!map.Open(inventory.transform.position))
        {
            inventory.Notify("Chưa cấu hình bản đồ khu vực này.");
            return;
        }
        animations.CancelPendingImpact();
        RefreshOverlays();
    }

    private void CloseMap()
    {
        map.Hide();
        closedFrame = Time.frameCount;
        RefreshOverlays();
    }

    private void Pause()
    {
        if (inventory.IsOpen || vitals.IsExhausted || BlocksGameplay) return;
        animations.CancelPendingImpact();
        sessionView.Open();
        RefreshOverlays();
    }

    private void Resume(string notice)
    {
        sessionView.Close();
        closedFrame = Time.frameCount;
        RefreshOverlays();
        inventory.Notify(notice);
    }

    private void VendorChanged()
    {
        if (!trade.IsOpen && shop.IsOpen) closedFrame = Time.frameCount;
        shop.Show(trade.Vendor);
        RefreshOverlays();
    }

    private void ToggleBook()
    {
        if (book.IsOpen) { CloseBook(); return; }
        if (vitals.IsExhausted || inventory.IsOpen || BlocksGameplay) return;
        animations.CancelPendingImpact();
        alert.AddToClassList("is-hidden");
        book.Open();
        RefreshOverlays();
    }

    private void CloseBook()
    {
        book.Hide();
        RefreshOverlays();
        closedFrame = Time.frameCount;
    }

    private void HomeChanged()
    {
        if (!home.IsOpen) closedFrame = Time.frameCount;
        RefreshOverlays();
    }

    private void HusbandryChanged()
    {
        if (!husbandry.IsOpen) closedFrame = Time.frameCount;
        penView.Refresh();
        RefreshOverlays();
    }

    private void RefreshOverlays()
    {
        bool modal = home.IsOpen || book.IsOpen || map.IsOpen || shop.IsOpen ||
            smith.IsOpen || dialogue.IsOpen || penView.IsOpen || sessionView.IsOpen;
        screen.EnableInClassList("has-modal", modal);
        hud.EnableInClassList("is-hidden", modal || inventory.IsOpen);
    }

    private void StaminaChanged(float current, float max)
    {
        vitalsView.ShowStamina(vitals);
        openBook.SetEnabled(!vitals.IsExhausted);
        openMap.SetEnabled(!vitals.IsExhausted);
        screen.EnableInClassList("exhausted", vitals.IsExhausted);
    }

    private void BalanceChanged()
    {
        coins.text = wallet.Balance.ToString();
        smith.Refresh();
        shop.Refresh();
    }

    private void ShowReward(JournalQuest quest)
    {
        rewardMessage.text = $"{quest.title}  ·  +{quest.GoldReward} vàng";
        rewardNotice.RemoveFromClassList("is-hidden");
        hideReward ??= rewardNotice.schedule.Execute(() => rewardNotice.AddToClassList("is-hidden"));
        hideReward.ExecuteLater(RewardNoticeMilliseconds);
    }

    private void JournalChanged()
    {
        if (book.IsOpen) book.Refresh();
        else if (session.Started) alert.RemoveFromClassList("is-hidden");
    }
}

// Hủy callback khi tắt giao diện để tránh đăng ký trùng khi bật lại.
internal abstract class MenuView : IDisposable
{
    protected readonly VisualElement Root;
    private Action unsubscribe;
    public bool IsOpen { get; private set; }

    protected MenuView(VisualElement root) => Root = root;

    protected Button Listen(string name, Action action) => Listen(Root.Q<Button>(name), action);

    protected Button Listen(Button button, Action action)
    {
        button.clicked += action;
        unsubscribe += () => button.clicked -= action;
        return button;
    }

    protected void SetOpen(bool open)
    {
        IsOpen = open;
        Root.EnableInClassList("is-hidden", !open);
    }

    public void Hide() => SetOpen(false);

    public virtual void Dispose()
    {
        Hide();
        unsubscribe?.Invoke();
        unsubscribe = null;
    }
}
