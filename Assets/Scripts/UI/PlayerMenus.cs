using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using UnityEngine.Video;

// UIDocument được gán trong prefab. UXML sở hữu toàn bộ cây giao diện, kể cả các ô lặp lại.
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
    [SerializeField] private Key backKey = Key.Escape;
    [SerializeField] private Key previousPageKey = Key.LeftArrow;
    [SerializeField] private Key nextPageKey = Key.RightArrow;
    [SerializeField] private GameSession session;
    [SerializeField] private VideoClip openingCredits;
    [SerializeField, Min(0.1f)] private float firstFrameTimeoutSeconds = 10f;
    [SerializeField] private PlayerHome home;

    private VisualElement hud, alert, screen;
    private Label coins;
    private Button openBook, pause;
    private TradeView shop;
    private PlayerHusbandry husbandry;
    private HusbandryView penView;
    private JournalView book;
    private SessionView sessionView;
    private PlayerData vitals;
    private VitalsView vitalsView;
    private int closedFrame = -1;

    // Giữ cả frame đóng UI: cú nhấp / Enter / Escape này không được gửi xuống thế giới.
    public bool BlocksGameplay => isActiveAndEnabled &&
        (home.IsOpen || trade.IsOpen || book?.IsOpen == true || sessionView?.IsOpen == true ||
         penView?.IsOpen == true || closedFrame == Time.frameCount);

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
        alert = hud.Q("journal-alert");
        openBook = hud.Q<Button>("journal-open");
        pause = hud.Q<Button>("pause-open");
        pause.tooltip = $"Tạm dừng ({backKey})";
        hud.Q<Label>("fatigue-message").text = $"Sắp kiệt sức! Ăn/uống ({inventory.FoodKeyLabel}) hoặc về nhà ngủ.";
        hud.Q<Label>("book-key").text = journalKey.ToString();
        hud.Q<Label>("book-name").text = journal.Definition.title;
        shop = new TradeView(root.Q("trade-screen"), trade, inventory.Model, wallet, copy);
        husbandry = GetComponent<PlayerHusbandry>();
        penView = new HusbandryView(root.Q("husbandry-screen"), husbandry);
        husbandry.Changed += HusbandryChanged;
        penView.Refresh();
        TryGetComponent<PlayerAudio>(out var sounds);
        book = new JournalView(root.Q("journal-screen"), journal, copy, CloseBook,
            sounds != null ? sounds.TurnPage : null);
        sessionView = new SessionView(root.Q("session-screen"), session, openingCredits, firstFrameTimeoutSeconds, Resume);
        vitals = GetComponent<PlayerData>();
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
        inventory.Model.Changed -= shop.Refresh;
        inventory.VisibilityChanged -= RefreshOverlays;
        home.VisibilityChanged -= HomeChanged;
        husbandry.Changed -= HusbandryChanged;
        husbandry.Close();
        penView.Dispose();
        wallet.Changed -= BalanceChanged;
        journal.Changed -= JournalChanged;
        trade.VendorChanged -= VendorChanged;
        openBook.clicked -= ToggleBook;
        pause.clicked -= Pause;
        session.Notice -= inventory.Notify;
        vitals.HealthChanged -= vitalsView.ShowHealth;
        vitals.StaminaChanged -= StaminaChanged;
        trade.Close();
        shop.Dispose();
        book.Dispose();
        sessionView.Dispose();
        RefreshOverlays();
        shop = null;
        penView = null;
        book = null;
        sessionView = null;
        vitalsView = null;
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || inventory.IsOpen) return;
        bool back = backKey != Key.None && keys[backKey].wasPressedThisFrame;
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
        else if (journalKey != Key.None && keys[journalKey].wasPressedThisFrame) ToggleBook();
        else if (book.IsOpen)
        {
            if (previousPageKey != Key.None && keys[previousPageKey].wasPressedThisFrame) book.Turn(-1);
            if (nextPageKey != Key.None && keys[nextPageKey].wasPressedThisFrame) book.Turn(1);
        }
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
        bool modal = home.IsOpen || book.IsOpen || shop.IsOpen || penView.IsOpen || sessionView.IsOpen;
        screen.EnableInClassList("has-modal", modal);
        hud.EnableInClassList("is-hidden", modal || inventory.IsOpen);
    }

    private void StaminaChanged(float current, float max)
    {
        vitalsView.ShowStamina(vitals);
        openBook.SetEnabled(!vitals.IsExhausted);
        screen.EnableInClassList("exhausted", vitals.IsExhausted);
    }

    private void BalanceChanged()
    {
        coins.text = wallet.Balance.ToString();
        shop.Refresh();
    }

    private void JournalChanged()
    {
        if (book.IsOpen) book.Refresh();
        else if (session.Started) alert.RemoveFromClassList("is-hidden");
    }
}

// Liên kết có vòng đời rõ ràng, tránh tích lũy callback khi tắt/bật lại Player.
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
