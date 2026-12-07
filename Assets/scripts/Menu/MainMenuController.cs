using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Главное меню: переключает экраны, хранит настройки и запускает заказы.
public class MainMenuController : MonoBehaviour
{
    [Header("Экраны")]
    [SerializeField] private GameObject mainScreen;
    [SerializeField] private GameObject orderScreen;
    [SerializeField] private GameObject settingsScreen;
    [SerializeField] private CanvasGroup fade;
    [SerializeField] private Button continueButton;
    [SerializeField] private Text progressText;

    [Header("Настройки")]
    [SerializeField] private Dropdown resolutionDropdown;
    [SerializeField] private Toggle fullscreenToggle;

    private static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720), new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
    };
    private bool loading;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshProgress();
        LoadSettings();
        Show(mainScreen);
        if (fade != null) StartCoroutine(FadeIn());
    }

    public void NewShift()
    {
        if (loading) return;
        GameProgress.BeginNewShift();
        StartCoroutine(LoadScene(GameProgress.SceneNames[0]));
    }

    public void ContinueShift()
    {
        if (!GameProgress.HasProgress || loading) return;
        StartCoroutine(LoadScene(GameProgress.SceneNames[GameProgress.LastOrder - 1]));
    }

    public void OpenOrders() { RefreshProgress(); Show(orderScreen); }
    public void OpenSettings() { LoadSettings(); Show(settingsScreen); }
    public void Back() => Show(mainScreen);

    public void LoadOrder(int orderNumber)
    {
        if (!GameProgress.IsUnlocked(orderNumber) || loading) return;
        GameProgress.SelectOrder(orderNumber);
        StartCoroutine(LoadScene(GameProgress.SceneNames[orderNumber - 1]));
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetResolution(int index)
    {
        index = Mathf.Clamp(index, 0, Resolutions.Length - 1);
        Vector2Int r = Resolutions[index];
        Screen.SetResolution(r.x, r.y, fullscreenToggle != null && fullscreenToggle.isOn);
        PlayerPrefs.SetInt("rw.resolution", index);
        PlayerPrefs.Save();
    }

    public void SetFullscreen(bool value)
    {
        Screen.fullScreen = value;
        PlayerPrefs.SetInt("rw.fullscreen", value ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void Show(GameObject target)
    {
        mainScreen.SetActive(target == mainScreen);
        orderScreen.SetActive(target == orderScreen);
        settingsScreen.SetActive(target == settingsScreen);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private void RefreshProgress()
    {
        bool has = GameProgress.HasProgress;
        continueButton.interactable = has;
        if (progressText != null) progressText.text = has
            ? $"Сдано заказов: {GameProgress.CompletedCount} / {GameProgress.OrderCount}"
            : "Смена ещё не начата";
        foreach (OrderSelectButton item in orderScreen.GetComponentsInChildren<OrderSelectButton>(true)) item.Refresh();
    }

    private void LoadSettings()
    {
        int resolution = Mathf.Clamp(PlayerPrefs.GetInt("rw.resolution", 2), 0, Resolutions.Length - 1);
        bool fullscreen = PlayerPrefs.GetInt("rw.fullscreen", Screen.fullScreen ? 1 : 0) != 0;
        resolutionDropdown.SetValueWithoutNotify(resolution);
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
    }

    private IEnumerator FadeIn()
    {
        fade.gameObject.SetActive(true);
        fade.blocksRaycasts = true;
        fade.alpha = 1f;
        for (float t = 0f; t < 0.65f; t += Time.unscaledDeltaTime)
        {
            fade.alpha = 1f - t / 0.65f;
            yield return null;
        }
        fade.alpha = 0f;
        fade.blocksRaycasts = false;
    }

    private IEnumerator LoadScene(string sceneName)
    {
        loading = true;
        fade.gameObject.SetActive(true);
        fade.blocksRaycasts = true;
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            fade.alpha = t / 0.35f;
            yield return null;
        }
        SceneManager.LoadScene(sceneName);
    }
}
