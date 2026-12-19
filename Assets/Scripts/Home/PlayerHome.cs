using System;
using Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// Giữ nguyên scene đang chơi, vị trí trước cửa và túi đồ. Scene trong nhà chỉ có UI.
[DisallowMultipleComponent, RequireComponent(typeof(PlayerData))]
public sealed class PlayerHome : MonoBehaviour
{
    [SerializeField, Tooltip("Đường dẫn scene nội thất đã bật trong Build Profiles.")]
    private string interiorPath = "Assets/Scenes/HomeInterior.unity";
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private CraftingBook recipes;

    private PlayerData vitals;
    private PlayerController player;
    private HomeView view;
    private Scene interior;
    private float previousScale;
    private bool transitioning;
    public bool IsOpen { get; private set; }
    public event Action VisibilityChanged;
    internal event Action CraftCompleted;
    internal event Action Slept;

    private void Awake()
    {
        vitals = GetComponent<PlayerData>();
        player = GetComponent<PlayerController>();
    }

    internal void Enter(HomeEntrance entrance)
    {
        if (!isActiveAndEnabled || IsOpen || transitioning || entrance == null ||
            !entrance.CanInteract(player) || !inventory.Model.Cursor.IsEmpty) return;

        var clock = TimeManager.Instance;
        if (clock == null || recipes == null || string.IsNullOrWhiteSpace(interiorPath) ||
            !Application.CanStreamedLevelBeLoaded(interiorPath))
        {
            Debug.LogError("PlayerHome: kiểm tra TimeManager, Crafting Book và HomeInterior trong Build Profiles.", this);
            inventory.Notify("Không thể vào nhà.");
            return;
        }

        previousScale = Time.timeScale;
        Time.timeScale = 0f;
        IsOpen = transitioning = true;
        VisibilityChanged?.Invoke();
        SceneManager.LoadSceneAsync(interiorPath, LoadSceneMode.Additive).completed += OnLoaded;
    }

    private void OnLoaded(AsyncOperation operation)
    {
        transitioning = false;
        interior = SceneManager.GetSceneByPath(interiorPath);
        if (!interior.isLoaded)
        {
            if (this == null || !IsOpen) return;
            Debug.LogError("Không nạp được scene HomeInterior.", this);
            Exit();
            return;
        }
        if (this == null || !IsOpen)
        {
            SceneManager.UnloadSceneAsync(interior);
            return;
        }

        foreach (var root in interior.GetRootGameObjects())
        {
            if (!root.TryGetComponent<UIDocument>(out var document) ||
                document.rootVisualElement?.Q("interior") == null) continue;
            view = new HomeView(document.rootVisualElement, recipes, inventory.Model, TimeManager.Instance,
                vitals, Crafted, Sleep, Exit);
            return;
        }
        Debug.LogError("HomeInterior: kiểm tra UI Document và HomeInterior.uxml ở gốc scene.", this);
        Exit();
    }

    internal void Back() => view?.Back();

    private void Crafted(CraftingRecipe recipe)
    {
        vitals.SpendWorkStamina(recipe.StaminaCost);
        CraftCompleted?.Invoke();
    }

    private void Sleep()
    {
        if (!IsOpen || view == null || transitioning) return;
        var clock = TimeManager.Instance;
        if (clock == null)
        {
            Debug.LogError("PlayerHome: không thể ngủ vì thiếu TimeManager.", this);
            return;
        }

        // Hồi trước khi sang ngày để bản tự lưu chứa đúng thể lực sau khi ngủ.
        vitals.RestoreStamina(vitals.MaxStamina);
        Exit();
        clock.EndDay();
        Slept?.Invoke();
    }

    private void Exit()
    {
        if (!IsOpen) return;
        view?.Dispose();
        view = null;
        IsOpen = false;
        Time.timeScale = previousScale;
        if (interior.isLoaded)
        {
            transitioning = true;
            SceneManager.UnloadSceneAsync(interior).completed += _ => transitioning = false;
        }
        VisibilityChanged?.Invoke();
    }

    private void OnDisable() => Exit();
}
