using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Прогресс смены: какие заказы открыты и какие уже сданы.
// Лежит в PlayerPrefs, чтобы меню знало, с чего продолжать.
public static class GameProgress
{
    public const int OrderCount = 8;
    public const string MenuScene = "MainMenu";

    private const string HighestKey = "rw.highestOrder";
    private const string LastKey = "rw.lastOrder";
    private const string DoneKey = "rw.completedMask";

    public static readonly string[] SceneNames =
    {
        "workshop", "Order02_Overheat", "Order03_LoadShift", "Order04_LongShift",
        "Order05_HotShop", "Order06_ColdStore", "Order07_WornDrive", "Order08_Emergency"
    };

    // Номер сданного заказа (1..8). Нужен окну итогов в игровых сценах.
    public static event Action<int> OrderCompleted;

    public static bool HasProgress => PlayerPrefs.HasKey(HighestKey);
    public static int HighestUnlocked => Mathf.Clamp(PlayerPrefs.GetInt(HighestKey, 1), 1, OrderCount);
    public static int LastOrder => Mathf.Clamp(PlayerPrefs.GetInt(LastKey, 1), 1, HighestUnlocked);

    public static int CompletedCount
    {
        get
        {
            int mask = PlayerPrefs.GetInt(DoneKey, 0);
            int count = 0;
            for (int i = 0; i < OrderCount; i++) if ((mask & (1 << i)) != 0) count++;
            return count;
        }
    }

    public static bool IsUnlocked(int order) => order >= 1 && order <= HighestUnlocked;

    public static bool IsGameScene(string scene) => Array.IndexOf(SceneNames, scene) >= 0;

    public static bool IsCompleted(int order)
    {
        if (order < 1 || order > OrderCount) return false;
        return (PlayerPrefs.GetInt(DoneKey, 0) & (1 << (order - 1))) != 0;
    }

    public static void BeginNewShift()
    {
        PlayerPrefs.SetInt(HighestKey, 1);
        PlayerPrefs.SetInt(LastKey, 1);
        PlayerPrefs.SetInt(DoneKey, 0);
        PlayerPrefs.Save();
    }

    public static void SelectOrder(int order)
    {
        if (!IsUnlocked(order)) return;
        PlayerPrefs.SetInt(LastKey, order);
        PlayerPrefs.Save();
    }

    public static void CompleteScene(string scene)
    {
        int index = Array.IndexOf(SceneNames, scene);
        if (index < 0) return;

        int order = index + 1;
        int next = Mathf.Min(OrderCount, order + 1);
        PlayerPrefs.SetInt(DoneKey, PlayerPrefs.GetInt(DoneKey, 0) | (1 << index));
        PlayerPrefs.SetInt(HighestKey, Mathf.Max(HighestUnlocked, next));
        PlayerPrefs.SetInt(LastKey, next);
        PlayerPrefs.Save();
        OrderCompleted?.Invoke(order);
    }

    public static void LoadOrder(int order)
    {
        if (!IsUnlocked(order)) return;
        SelectOrder(order);
        SceneManager.LoadScene(SceneNames[order - 1]);
    }
}
