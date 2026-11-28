using UnityEngine;
using UnityEngine.UI;

// Полоска на стенде: подпись и заполнение от 0 до 1.
public class StatBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private Text label;

    public void Show(float value, string text, Color color)
    {
        fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        fillImage.color = color;
        label.text = text;
    }
}
