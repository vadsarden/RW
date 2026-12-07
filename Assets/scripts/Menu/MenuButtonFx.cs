using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Кнопка главного меню плавно увеличивается под курсором и слегка проседает при нажатии.
// Масштаб ведём через SmoothDamp: скорость сохраняется между кадрами, поэтому
// быстрый уход курсора гасится, а не обрывается рывком.
[RequireComponent(typeof(Button))]
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.05f;
    [SerializeField] private float pressScale = 1.02f;
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private Text label;
    [SerializeField] private Image accent;

    private Button button;
    private RectTransform rect;
    private Vector2 basePosition;
    private float scale = 1f;
    private float scaleVelocity;
    private bool hovered, pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;
        if (label == null) label = GetComponentInChildren<Text>();
    }

    private void OnDisable()
    {
        hovered = pressed = false;
        scale = 1f;
        scaleVelocity = 0f;
        rect.anchoredPosition = basePosition;
        rect.localScale = Vector3.one;
        if (accent != null) accent.color = WithAlpha(accent.color, 0f);
    }

    private void Update()
    {
        bool active = hovered && button.interactable;
        float target = active ? (pressed ? pressScale : hoverScale) : 1f;

        scale = Mathf.SmoothDamp(scale, target, ref scaleVelocity, smoothTime,
            Mathf.Infinity, Time.unscaledDeltaTime);

        // Положение кнопка больше не меняет: прежний сдвиг вправо убран.
        rect.anchoredPosition = basePosition;
        rect.localScale = Vector3.one * scale;

        // Подсветка привязана к текущему масштабу, поэтому идёт с ним синхронно.
        if (accent != null)
        {
            float k = Mathf.Clamp01((scale - 1f) / Mathf.Max(0.0001f, hoverScale - 1f));
            accent.color = WithAlpha(accent.color, k);
        }

        if (label != null && !button.interactable)
            label.color = new Color(0.55f, 0.53f, 0.50f, 1f);
    }

    private static Color WithAlpha(Color c, float a)
    {
        c.a = Mathf.Clamp01(a);
        return c;
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) { hovered = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
}
