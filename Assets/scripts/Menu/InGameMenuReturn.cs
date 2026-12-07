using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Выход в главное меню из заказа. Окно собирается кодом и добавляется в сцену само,
// поэтому игровые сцены и логика испытания остаются нетронутыми.
// Esc - вопрос «Вернуться в меню?», после восьмого заказа - итог смены.
public class InGameMenuReturn : MonoBehaviour
{
    private const float PanelWidth = 480f;
    private const float ButtonWidth = 200f;
    private const float ButtonGap = 16f;

    private GameObject overlay;
    private Text titleText;
    private Text bodyText;
    private Button menuButton;
    private Button stayButton;
    private bool shiftOver;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!GameProgress.IsGameScene(scene.name)) return;
        if (FindAnyObjectByType<InGameMenuReturn>() != null) return;
        GameObject go = new GameObject("InGameMenuReturn");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<InGameMenuReturn>();
    }

    private void Awake()
    {
        Build();
        overlay.SetActive(false);
        GameProgress.OrderCompleted += OnOrderCompleted;
    }

    private void OnDestroy() => GameProgress.OrderCompleted -= OnOrderCompleted;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
        if (!overlay.activeSelf) AskConfirm();
        else if (!shiftOver) overlay.SetActive(false);
    }

    // Итог смены показывается только после последнего заказа.
    private void OnOrderCompleted(int orderNumber)
    {
        if (orderNumber != GameProgress.OrderCount) return;
        shiftOver = true;
        titleText.text = "Смена завершена!";
        bodyText.text = "Все восемь заказов выполнены.\nОтличная работа!";
        stayButton.gameObject.SetActive(false);
        Center(menuButton, 0f);
        overlay.SetActive(true);
    }

    private void AskConfirm()
    {
        titleText.text = "Вернуться в меню?";
        bodyText.text = "Прогресс текущего испытания будет потерян.";
        stayButton.gameObject.SetActive(true);
        Center(menuButton, -(ButtonWidth + ButtonGap) * 0.5f);
        overlay.SetActive(true);
    }

    private static void Center(Button button, float offsetX)
    {
        ((RectTransform)button.transform).anchoredPosition = new Vector2(offsetX, 20f);
    }

    // ---------- Сборка окна ----------

    private void Build()
    {
        GameObject canvasGo = new GameObject("InGameReturnCanvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasGo, gameObject.scene);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;

        // Затемнение и есть весь оверлей: пока оно выключено, клики по деталям проходят свободно.
        overlay = Rect(canvasGo.transform, "Dim");
        RectTransform dim = (RectTransform)overlay.transform;
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.offsetMin = dim.offsetMax = Vector2.zero;
        overlay.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        GameObject panel = Rect(overlay.transform, "Panel");
        RectTransform panelRt = (RectTransform)panel.transform;
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(PanelWidth, 240f);
        panel.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.14f, 0.97f);

        titleText = Label(panel.transform, "Title", 24, FontStyle.Bold, new Color(1f, 0.65f, 0.1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -64f), new Vector2(-24f, -16f));
        bodyText = Label(panel.transform, "Body", 16, FontStyle.Normal, new Color(0.88f, 0.88f, 0.88f),
            new Vector2(0f, 0.35f), new Vector2(1f, 0.72f), new Vector2(24f, 0f), new Vector2(-24f, 0f));

        menuButton = PanelButton(panel.transform, "MenuButton", "В МЕНЮ", new Color(0.85f, 0.4f, 0.1f));
        menuButton.onClick.AddListener(() => SceneManager.LoadScene(GameProgress.MenuScene));

        stayButton = PanelButton(panel.transform, "StayButton", "ОСТАТЬСЯ", new Color(0.25f, 0.25f, 0.28f));
        stayButton.onClick.AddListener(() => overlay.SetActive(false));
        Center(stayButton, (ButtonWidth + ButtonGap) * 0.5f);
    }

    private static GameObject Rect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static Text Label(Transform parent, string name, int size, FontStyle style, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = Rect(parent, name);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.supportRichText = false;
        return text;
    }

    // Две кнопки по 200 ед. с зазором 16 укладываются в панель шириной 480.
    private static Button PanelButton(Transform parent, string name, string caption, Color color)
    {
        GameObject go = Rect(parent, name);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(ButtonWidth, 44f);
        rt.anchoredPosition = new Vector2(0f, 20f);

        Image image = go.AddComponent<Image>();
        image.color = color;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.55f, 0.15f);
        colors.pressedColor = new Color(0.6f, 0.28f, 0.06f);
        button.colors = colors;

        Text label = Label(rt, "Label", 15, FontStyle.Bold, Color.white,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        label.text = caption;
        return button;
    }
}
