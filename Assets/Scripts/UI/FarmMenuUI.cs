using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Runtime-created pause/main menu and item browser. It owns only its Canvas,
/// so gameplay scenes do not need shared hierarchy edits.
/// </summary>
public sealed class FarmMenuUI : MonoBehaviour
{
    static FarmMenuUI instance;

    FarmMenuCatalog catalog;
    Canvas canvas;
    GameObject menuScreen;
    GameObject inventoryScreen;
    GameObject bagScreen;
    GameObject messageScreen;
    Button quickBagButton;
    Transform itemGrid;
    Transform bagGrid;
    TMP_Text itemCountText;
    TMP_Text bagCountText;
    TMP_Text bagEmptyText;
    TMP_Text itemDetailsText;
    TMP_Text itemDetailsTitle;
    Image itemDetailsIcon;
    ItemCategory? selectedCategory;
    ItemData selectedItem;
    bool menuOpen;
    bool bagReturnsToMenu;
    TMP_Text primaryMenuButtonText;

    readonly Dictionary<ItemCategory, string> categoryNames = new()
    {
        { ItemCategory.Seed, "Hạt giống" },
        { ItemCategory.Crop, "Nông sản" },
        { ItemCategory.Tool, "Công cụ" },
        { ItemCategory.Resource, "Tài nguyên" },
        { ItemCategory.AnimalProduct, "Sản phẩm vật nuôi" },
        { ItemCategory.Material, "Vật liệu" },
        { ItemCategory.Fertilizer, "Phân bón" },
        { ItemCategory.Processed, "Đồ chế biến" }
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateForScene()
    {
        if (instance != null || FindFirstObjectByType<FarmMenuUI>() != null) return;
        var go = new GameObject("Farm Menu UI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<FarmMenuUI>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        catalog = Resources.Load<FarmMenuCatalog>("FarmMenuCatalog");
#if UNITY_EDITOR
        if (catalog == null) catalog = LoadEditorCatalog();
#endif
        BuildCanvas();
        BuildMenuScreen();
        BuildInventoryScreen();
        BuildBagScreen();
        BuildMessageScreen();
        BuildQuickBagButton();
        SceneManager.sceneLoaded += HandleSceneLoaded;
        PlayerInventory.Changed += RefreshBag;
        // Nha_kho is the current build entry scene, so it gets the title menu.
        // Other scenes remain immediately playable when opened directly in the editor.
        SetMenu(SceneManager.GetActiveScene().name == "Nha_kho");
    }

#if UNITY_EDITOR
    static FarmMenuCatalog LoadEditorCatalog()
    {
        // Play Mode can be previewed immediately before the shared catalog asset
        // is generated. Player builds use the committed Resources asset instead.
        var runtimeCatalog = ScriptableObject.CreateInstance<FarmMenuCatalog>();
        T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
        runtimeCatalog.panelWood = Load<Sprite>("Assets/Art/UI/Sprites/ui_panel_wood.png");
        runtimeCatalog.panelDark = Load<Sprite>("Assets/Art/UI/Sprites/ui_panel_dark.png");
        runtimeCatalog.buttonGreen = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_green_normal.png");
        runtimeCatalog.buttonWood = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_wood_normal.png");
        runtimeCatalog.buttonRed = Load<Sprite>("Assets/Art/UI/Sprites/ui_btn_red_normal.png");
        runtimeCatalog.slot = Load<Sprite>("Assets/Art/UI/Sprites/ui_slot.png");
        runtimeCatalog.ribbonRed = Load<Sprite>("Assets/Art/UI/Sprites/ui_ribbon_red.png");
        runtimeCatalog.items = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Data/Items" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<ItemData>)
            .Where(item => item != null)
            .OrderBy(item => item.category)
            .ThenBy(item => item.displayName)
            .ToArray();
        return runtimeCatalog;
    }
#endif

    void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (bagScreen.activeSelf)
            {
                CloseBag();
                return;
            }
            if (inventoryScreen.activeSelf || messageScreen.activeSelf) ShowMenu();
            else SetMenu(!menuOpen);
        }
        if (Keyboard.current.tabKey.wasPressedThisFrame)
            ShowMenu();
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (menuScreen == null) return;
        SetMenu(scene.name == "Nha_kho");
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        PlayerInventory.Changed -= RefreshBag;
        if (instance == this) instance = null;
        if (TimeManager.Instance != null) TimeManager.Instance.SetPaused(false);
    }

    void BuildCanvas()
    {
        var canvasObject = new GameObject("Farm Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = 0.5f;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
    }

    void BuildMenuScreen()
    {
        menuScreen = FullScreen("Pause Menu");
        AddImage(menuScreen.transform, null, new Color(0.02f, 0.04f, 0.08f, 0.18f));

        var panel = new GameObject("Main Menu Content", typeof(RectTransform));
        panel.transform.SetParent(menuScreen.transform, false);
        var panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        var titleRibbon = Panel(panel.transform, new Vector2(0, 145), new Vector2(360, 72), catalog?.ribbonRed);
        AddText(titleRibbon.transform, "LIVING FARM", 30, Color.white, new Vector2(0, 2), new Vector2(320, 42));
        AddText(panel.transform, "~ A COZY FARM LIFE ~", 14, new Color(1f, .9f, .65f), new Vector2(0, 94), new Vector2(360, 28));
        var buttons = new[] { "Bắt đầu game", "Túi đồ", "Cẩm nang vật phẩm", "Cài đặt", "Credits", "Thoát" };
        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            var button = Button(panel.transform, buttons[i], new Vector2(0, 48 - i * 43), new Vector2(260, 38), i == 5 ? catalog?.buttonRed : catalog?.buttonGreen);
            if (index == 0) primaryMenuButtonText = button.GetComponentInChildren<TMP_Text>();
            button.onClick.AddListener(() =>
            {
                if (index == 0)
                {
                    if (SceneManager.GetActiveScene().name == "Nha_kho") SceneManager.LoadScene("Start_Base");
                    else SetMenu(false);
                }
                else if (index == 1) ShowBag(true);
                else if (index == 2) ShowInventory();
                else if (index == 3) ShowMessage("Cài đặt", "Phần cài đặt sẽ được bổ sung sau.\n\nPhím tắt hiện tại:\nI / Tab  Mở túi đồ\nEsc       Mở hoặc đóng menu");
                else if (index == 4) ShowMessage("Credits", "Living Farm\n\nMột dự án game nông trại 2D của nhóm.");
                else Application.Quit();
            });
        }
        AddText(panel.transform, "I / Tab: túi đồ    Esc: đóng menu", 12, new Color(1, 1, 1, .82f), new Vector2(0, -215), new Vector2(420, 24));
        AddText(panel.transform, "v0.1", 12, new Color(1, 1, 1, .8f), new Vector2(-430, -235), new Vector2(70, 22), TextAlignmentOptions.Left);
    }

    void BuildInventoryScreen()
    {
        inventoryScreen = FullScreen("Inventory Screen");
        AddImage(inventoryScreen.transform, null, new Color(0.04f, 0.05f, 0.1f, .72f));
        var panel = Panel(inventoryScreen.transform, Vector2.zero, new Vector2(900, 500), catalog?.panelWood);
        AddText(panel.transform, "CẨM NANG VẬT PHẨM", 28, Color.white, new Vector2(0, 214), new Vector2(650, 42));
        AddText(panel.transform, "Khám phá các vật phẩm trong Living Farm", 13, new Color(1f, .85f, .6f), new Vector2(0, 184), new Vector2(650, 24));
        var close = Button(panel.transform, "×", new Vector2(410, 214), new Vector2(38, 34), catalog?.buttonRed);
        close.onClick.AddListener(ShowMenu);

        var categoryPanel = Panel(panel.transform, new Vector2(-345, -5), new Vector2(155, 350), catalog?.panelDark);
        AddText(categoryPanel.transform, "Nhóm vật phẩm", 16, new Color(1f, .9f, .7f), new Vector2(0, 145), new Vector2(145, 30));
        var all = Button(categoryPanel.transform, "Tất cả", new Vector2(0, 110), new Vector2(135, 30), catalog?.buttonGreen);
        all.onClick.AddListener(() => SelectCategory(null));
        int row = 0;
        foreach (ItemCategory category in Enum.GetValues(typeof(ItemCategory)))
        {
            var categoryButton = Button(categoryPanel.transform, categoryNames[category], new Vector2(0, 75 - row++ * 32), new Vector2(135, 27), catalog?.buttonWood);
            categoryButton.onClick.AddListener(() => SelectCategory(category));
        }

        var center = Panel(panel.transform, new Vector2(25, -5), new Vector2(410, 350), catalog?.panelDark);
        itemCountText = AddText(center.transform, "Tất cả vật phẩm", 17, new Color(1f, .9f, .7f), new Vector2(0, 145), new Vector2(390, 30));
        var scrollObject = new GameObject("Item Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
        scrollObject.transform.SetParent(center.transform, false);
        var scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.sizeDelta = new Vector2(380, 275);
        scrollRect.anchoredPosition = new Vector2(0, -8);
        scrollObject.GetComponent<Image>().color = new Color(0, 0, 0, .08f);
        var content = new GameObject("Item Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(scrollObject.transform, false);
        itemGrid = content.transform;
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        var grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(85, 85);
        grid.spacing = new Vector2(5, 5);
        grid.padding = new RectOffset(6, 6, 6, 6);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        var fitter = content.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.content = content.GetComponent<RectTransform>();
        scroll.horizontal = false;
        scroll.vertical = true;

        var details = Panel(panel.transform, new Vector2(355, -5), new Vector2(190, 350), catalog?.panelDark);
        AddText(details.transform, "Chi tiết vật phẩm", 16, new Color(1f, .9f, .7f), new Vector2(0, 145), new Vector2(180, 30));
        var iconObject = new GameObject("Selected Item Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(details.transform, false);
        var iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(80, 80); iconRect.anchoredPosition = new Vector2(0, 72);
        itemDetailsIcon = iconObject.GetComponent<Image>(); itemDetailsIcon.preserveAspect = true;
        itemDetailsTitle = AddText(details.transform, "Chọn một vật phẩm", 17, Color.white, new Vector2(0, -5), new Vector2(180, 38));
        itemDetailsText = AddText(details.transform, "Chọn một ô để xem thông tin.", 12, new Color(1, 1, 1, .8f), new Vector2(0, -92), new Vector2(170, 105));
        AddText(panel.transform, "I / Tab: mở cẩm nang    Esc: quay lại", 12, new Color(1, 1, 1, .8f), new Vector2(0, -224), new Vector2(700, 24));
        SelectCategory(null);
    }

    void BuildMessageScreen()
    {
        messageScreen = FullScreen("Message");
        AddImage(messageScreen.transform, null, new Color(0, 0, 0, .65f));
        var panel = Panel(messageScreen.transform, Vector2.zero, new Vector2(480, 270), catalog?.panelWood);
        var title = AddText(panel.transform, "", 25, Color.white, new Vector2(0, 70), new Vector2(420, 45));
        var body = AddText(panel.transform, "", 16, new Color(1, 1, 1, .85f), new Vector2(0, -15), new Vector2(400, 110));
        var close = Button(panel.transform, "Đóng", new Vector2(0, -92), new Vector2(150, 38), catalog?.buttonGreen);
        close.onClick.AddListener(ShowMenu);
        messageScreen.AddComponent<MessageReferences>().Set(title, body);
    }

    void BuildBagScreen()
    {
        bagScreen = FullScreen("Player Inventory");
        AddImage(bagScreen.transform, null, new Color(0.04f, 0.05f, 0.1f, .72f));
        var panel = Panel(bagScreen.transform, Vector2.zero, new Vector2(760, 450), catalog?.panelWood);
        AddText(panel.transform, "TÚI ĐỒ CỦA BẠN", 26, Color.white, new Vector2(0, 190), new Vector2(520, 38));
        AddText(panel.transform, "Vật phẩm nhận được khi chặt cây, thu hoạch và nhặt đồ", 12, new Color(1f, .85f, .6f), new Vector2(0, 162), new Vector2(620, 24));
        var close = Button(panel.transform, "×", new Vector2(345, 188), new Vector2(38, 34), catalog?.buttonRed);
        close.onClick.AddListener(ShowMenu);

        bagCountText = AddText(panel.transform, "0 loại vật phẩm", 16, new Color(1f, .9f, .7f), new Vector2(0, 130), new Vector2(620, 26));
        var scrollObject = new GameObject("Bag Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
        scrollObject.transform.SetParent(panel.transform, false);
        var scrollRect = scrollObject.GetComponent<RectTransform>();
        scrollRect.sizeDelta = new Vector2(660, 300);
        scrollRect.anchoredPosition = new Vector2(0, -28);
        scrollObject.GetComponent<Image>().color = new Color(0, 0, 0, .12f);

        var content = new GameObject("Bag Grid", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(scrollObject.transform, false);
        bagGrid = content.transform;
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        var grid = content.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(105, 105);
        grid.spacing = new Vector2(8, 8);
        grid.padding = new RectOffset(12, 12, 12, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.UpperCenter;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = scrollObject.GetComponent<ScrollRect>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;

        bagEmptyText = AddText(panel.transform, "Túi đồ đang trống", 18, new Color(1, 1, 1, .7f), new Vector2(0, -25), new Vector2(500, 36));
        AddText(panel.transform, "I / Tab: đóng túi đồ    Esc: quay lại", 12, new Color(1, 1, 1, .8f), new Vector2(0, -205), new Vector2(600, 24));
        RefreshBag();
    }

    void BuildQuickBagButton()
    {
        quickBagButton = Button(canvas.transform, "", new Vector2(430, 225), new Vector2(54, 54), catalog?.buttonGreen);
        quickBagButton.onClick.AddListener(() => ShowBag(false));

        var icon = new GameObject("Backpack Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(quickBagButton.transform, false);
        var image = icon.GetComponent<Image>();
        image.sprite = catalog?.backpackIcon;
        image.preserveAspect = true;
        image.raycastTarget = false;
        var rect = icon.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(34, 34);
        rect.anchoredPosition = Vector2.zero;
    }

    void RefreshBag()
    {
        if (bagGrid == null) return;
        foreach (Transform child in bagGrid) Destroy(child.gameObject);

        var entries = PlayerInventory.Items
            .Where(pair => pair.Key != null && pair.Value > 0)
            .OrderBy(pair => pair.Key.category)
            .ThenBy(pair => pair.Key.displayName)
            .ToList();
        bagCountText.text = $"{entries.Count} loại vật phẩm";
        bagEmptyText.gameObject.SetActive(entries.Count == 0);
        foreach (var entry in entries) CreateBagSlot(entry.Key, entry.Value);
    }

    void CreateBagSlot(ItemData item, int amount)
    {
        var button = Button(bagGrid, item.displayName, Vector2.zero, new Vector2(105, 105), catalog?.slot);
        var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(button.transform, false);
        var iconImage = icon.GetComponent<Image>();
        iconImage.sprite = item.icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        var iconRect = icon.GetComponent<RectTransform>();
        iconRect.sizeDelta = new Vector2(58, 58);
        iconRect.anchoredPosition = new Vector2(0, 14);
        var label = button.GetComponentInChildren<TMP_Text>();
        label.fontSize = 11;
        label.alignment = TextAlignmentOptions.Bottom;
        AddText(button.transform, $"x{amount}", 13, Color.white, new Vector2(34, 35), new Vector2(36, 22));
    }

    void SelectCategory(ItemCategory? category)
    {
        selectedCategory = category;
        foreach (Transform child in itemGrid) Destroy(child.gameObject);
        var items = CatalogItems().Where(i => !category.HasValue || i.category == category.Value).ToList();
        itemCountText.text = category.HasValue ? $"{categoryNames[category.Value]} · {items.Count}" : $"Tất cả vật phẩm · {items.Count}";
        foreach (var item in items) CreateItemSlot(item);
        if (items.Count > 0) SelectItem(items[0]);
    }

    IEnumerable<ItemData> CatalogItems()
    {
        if (catalog?.items != null && catalog.items.Length > 0) return catalog.items.Where(i => i != null);
        return Array.Empty<ItemData>();
    }

    void CreateItemSlot(ItemData item)
    {
        var button = Button(itemGrid, item.displayName, Vector2.zero, new Vector2(85, 85), catalog?.slot);
        var image = button.GetComponent<Image>();
        var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(button.transform, false);
        var iconImage = icon.GetComponent<Image>(); iconImage.sprite = item.icon; iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        var iconRect = icon.GetComponent<RectTransform>(); iconRect.sizeDelta = new Vector2(45, 45); iconRect.anchoredPosition = new Vector2(0, 13);
        var label = button.GetComponentInChildren<TMP_Text>(); label.fontSize = 10; label.alignment = TextAlignmentOptions.Bottom;
        button.onClick.AddListener(() => SelectItem(item));
    }

    void SelectItem(ItemData item)
    {
        selectedItem = item;
        itemDetailsIcon.sprite = item.icon;
        itemDetailsTitle.text = item.displayName;
        string category = categoryNames.TryGetValue(item.category, out var name) ? name : item.category.ToString();
        itemDetailsText.text = $"{category}\n\n{item.description}\n\nGiá mua: {item.buyPrice} xu\nGiá bán: {item.sellPrice} xu\nXếp chồng tối đa: {item.maxStack}";
    }

    void ShowInventory() { menuScreen.SetActive(false); bagScreen.SetActive(false); inventoryScreen.SetActive(true); messageScreen.SetActive(false); quickBagButton?.gameObject.SetActive(false); menuOpen = true; PauseGame(true); }
    void ShowBag(bool returnToMenu)
    {
        bagReturnsToMenu = returnToMenu;
        menuScreen.SetActive(false);
        inventoryScreen.SetActive(false);
        bagScreen.SetActive(true);
        messageScreen.SetActive(false);
        quickBagButton?.gameObject.SetActive(false);
        menuOpen = true;
        RefreshBag();
        PauseGame(true);
    }
    void CloseBag()
    {
        if (bagReturnsToMenu)
        {
            ShowMenu();
            return;
        }
        bagScreen.SetActive(false);
        menuOpen = false;
        PauseGame(false);
        quickBagButton?.gameObject.SetActive(true);
    }
    void ShowMenu()
    {
        if (bagScreen.activeSelf && !bagReturnsToMenu)
        {
            CloseBag();
            return;
        }
        SetMenu(true);
    }
    void SetMenu(bool open)
    {
        menuOpen = open;
        menuScreen.SetActive(open);
        inventoryScreen.SetActive(false);
        bagScreen.SetActive(false);
        messageScreen.SetActive(false);
        quickBagButton?.gameObject.SetActive(!open);
        if (primaryMenuButtonText != null)
            primaryMenuButtonText.text = SceneManager.GetActiveScene().name == "Nha_kho" ? "Bắt đầu game" : "Tiếp tục";
        PauseGame(open);
    }

    void ShowMessage(string title, string body)
    {
        menuScreen.SetActive(false); inventoryScreen.SetActive(false); bagScreen.SetActive(false); messageScreen.SetActive(true); quickBagButton?.gameObject.SetActive(false); menuOpen = true; PauseGame(true);
        var refs = messageScreen.GetComponent<MessageReferences>(); refs.title.text = title; refs.body.text = body;
    }

    void PauseGame(bool paused)
    {
        if (TimeManager.Instance != null) TimeManager.Instance.SetPaused(paused);
    }

    GameObject FullScreen(string name)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(canvas.transform, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return go;
    }

    GameObject Panel(Transform parent, Vector2 position, Vector2 size, Sprite sprite)
    {
        var go = new GameObject("Panel", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = size; rect.anchoredPosition = position;
        var image = go.GetComponent<Image>(); image.sprite = sprite; image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple; image.color = sprite != null ? Color.white : new Color(.16f, .1f, .08f, .96f);
        return go;
    }

    Image AddImage(Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject("Background", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; go.transform.SetAsFirstSibling();
        var image = go.GetComponent<Image>(); image.sprite = sprite; image.color = color; return image;
    }

    TMP_Text AddText(Transform parent, string text, float size, Color color, Vector2 position, Vector2 dimensions, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = dimensions; rect.anchoredPosition = position;
        var label = go.GetComponent<TextMeshProUGUI>(); label.text = text; label.fontSize = size; label.color = color; label.alignment = alignment; label.textWrappingMode = TextWrappingModes.Normal; label.raycastTarget = false; return label;
    }

    Button Button(Transform parent, string text, Vector2 position, Vector2 size, Sprite sprite)
    {
        var go = new GameObject("Button_" + text, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = size; rect.anchoredPosition = position;
        var image = go.GetComponent<Image>(); image.sprite = sprite; image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple; image.color = sprite != null ? Color.white : new Color(.45f, .28f, .15f);
        var button = go.GetComponent<Button>(); button.targetGraphic = image;
        AddText(go.transform, text, 15, Color.white, Vector2.zero, size - new Vector2(10, 6));
        return button;
    }

    sealed class MessageReferences : MonoBehaviour
    {
        public TMP_Text title, body;
        public void Set(TMP_Text newTitle, TMP_Text newBody) { title = newTitle; body = newBody; }
    }
}
