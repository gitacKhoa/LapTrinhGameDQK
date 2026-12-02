using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Túi đồ của nhân vật. Dữ liệu tồn tại khi chuyển scene và phát sự kiện để UI tự cập nhật.
public sealed class PlayerInventory : MonoBehaviour
{
    static PlayerInventory instance;
    readonly Dictionary<ItemData, int> items = new();

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("Player Inventory");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PlayerInventory>();
    }

    public static IReadOnlyDictionary<ItemData, int> Items
    {
        get
        {
            EnsureCreated();
            return instance.items;
        }
    }

    public static bool Add(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        EnsureCreated();
        instance.items.TryGetValue(item, out var current);
        instance.items[item] = Mathf.Min(item.maxStack, current + amount);
        Changed?.Invoke();
        return true;
    }

    public static bool AddById(string id, int amount = 1)
    {
        return Add(FindItem(id), amount);
    }

    public static ItemData FindItem(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;

        var resourceItem = Resources.LoadAll<ItemData>(string.Empty)
            .FirstOrDefault(item => item != null && string.Equals(item.id, id, StringComparison.OrdinalIgnoreCase));
        if (resourceItem != null) return resourceItem;

#if UNITY_EDITOR
        foreach (var guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item != null && string.Equals(item.id, id, StringComparison.OrdinalIgnoreCase))
                return item;
        }
#endif
        return null;
    }

    static void EnsureCreated()
    {
        if (instance != null) return;
        Create();
    }
}
