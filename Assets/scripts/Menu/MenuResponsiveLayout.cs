using UnityEngine;
using UnityEngine.UI;

// Сетка заказов под разные пропорции окна: на узких экранах четыре колонки не помещаются.
// Канвас тянется по высоте, поэтому о формате судим по его ширине.
[ExecuteAlways]
public class MenuResponsiveLayout : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private GridLayoutGroup orderGrid;

    private float lastWidth = -1f;

    private void OnEnable()
    {
        Apply(true);
    }

    private void Update()
    {
        Apply(false);
    }

    private void Apply(bool force)
    {
        if (canvasRect == null || orderGrid == null) return;
        float width = canvasRect.rect.width;
        if (!force && Mathf.Abs(width - lastWidth) < 0.5f) return;
        lastWidth = width;

        bool compact = width < 1050f;
        orderGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        orderGrid.constraintCount = compact ? 2 : 4;
        orderGrid.spacing = compact ? new Vector2(12f, 10f) : new Vector2(16f, 16f);

        float availableWidth = Mathf.Max(300f, orderGrid.GetComponent<RectTransform>().rect.width);
        float cellWidth = (availableWidth - orderGrid.spacing.x * (orderGrid.constraintCount - 1)) /
                          orderGrid.constraintCount;
        orderGrid.cellSize = compact ? new Vector2(cellWidth, 100f) : new Vector2(cellWidth, 200f);

        foreach (Transform card in orderGrid.transform)
            ApplyCard(card, compact);
    }

    private static void ApplyCard(Transform card, bool compact)
    {
        RectTransform number = FindRect(card, "Number");
        RectTransform title = FindRect(card, "Title");
        RectTransform brief = FindRect(card, "Brief");
        RectTransform status = FindRect(card, "Status");

        if (brief != null) brief.gameObject.SetActive(!compact);
        if (!compact) return;

        SetOffsets(number, new Vector2(12f, -28f), new Vector2(-12f, -8f), true);
        SetOffsets(title, new Vector2(12f, -59f), new Vector2(-12f, -30f), true);
        SetOffsets(status, new Vector2(12f, 8f), new Vector2(-12f, 28f), false);

        Text titleText = title == null ? null : title.GetComponent<Text>();
        if (titleText != null)
        {
            titleText.fontSize = 16;
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 12;
            titleText.resizeTextMaxSize = 16;
        }
    }

    private static RectTransform FindRect(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        return child as RectTransform;
    }

    private static void SetOffsets(RectTransform rt, Vector2 min, Vector2 max, bool topAnchored)
    {
        if (rt == null) return;
        rt.anchorMin = topAnchored ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = topAnchored ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.offsetMin = min;
        rt.offsetMax = max;
    }
}
