using System;
using UnityEngine;
using UnityEngine.UI;

// Карточка заказа на экране выбора: название и условия берёт из OrderData,
// доступность - из прогресса смены.
public class OrderSelectButton : MonoBehaviour
{
    [SerializeField] private int orderNumber = 1;
    [SerializeField] private OrderData order;
    [SerializeField] private MainMenuController menu;
    [SerializeField] private Button button;
    [SerializeField] private Image frame;
    [SerializeField] private Text titleText;
    [SerializeField] private Text briefText;
    [SerializeField] private Text statusText;

    private static readonly Color Open = new Color(0.98f, 0.95f, 0.88f);
    private static readonly Color Locked = new Color(0.78f, 0.74f, 0.68f);
    private static readonly Color Done = new Color(0.86f, 0.94f, 0.86f);
    private static readonly Color Ink = new Color(0.17f, 0.16f, 0.15f);
    private static readonly Color DoneInk = new Color(0.22f, 0.55f, 0.28f);
    private static readonly Color OpenInk = new Color(0.85f, 0.45f, 0.12f);
    private static readonly Color LockInk = new Color(0.30f, 0.27f, 0.24f);

    private int statusFontSize;

    public void Setup(int number, OrderData data, MainMenuController owner,
        Image cardFrame, Text title, Text brief, Text status)
    {
        orderNumber = number;
        order = data;
        menu = owner;
        button = GetComponent<Button>();
        frame = cardFrame;
        titleText = title;
        briefText = brief;
        statusText = status;
    }

    // В OrderData заголовок вида "Заказ № 1 - Плавный подъём", а номер на карточке
    // стоит отдельной строкой. Оставляем только название, сами заказы не трогаем.
    public static string ShortTitle(string full, int number)
    {
        if (string.IsNullOrEmpty(full)) return "Заказ № " + number;
        int cut = full.IndexOf(" - ", StringComparison.Ordinal);
        return cut < 0 ? full.Trim() : full.Substring(cut + 3).Trim();
    }

    public void Refresh()
    {
        bool available = GameProgress.IsUnlocked(orderNumber);
        bool completed = GameProgress.IsCompleted(orderNumber);

        button.interactable = available;
        frame.color = !available ? Locked : completed ? Done : Open;
        // У закрытого заказа только номер и пометка, чтобы ничего не выдать заранее.
        titleText.gameObject.SetActive(available);
        briefText.gameObject.SetActive(available);
        if (available)
        {
            titleText.text = ShortTitle(order != null ? order.title : "", orderNumber);
            briefText.text = order != null ? order.Format(order.brief) : "";
            titleText.color = briefText.color = Ink;
        }

        if (statusFontSize == 0) statusFontSize = statusText.fontSize;
        statusText.text = !available ? "ЗАБЛОКИРОВАН" : completed ? "ВЫПОЛНЕН" : "ДОСТУПЕН";
        statusText.color = !available ? LockInk : completed ? DoneInk : OpenInk;
        statusText.fontStyle = FontStyle.Bold;
        statusText.fontSize = available ? statusFontSize : statusFontSize + 4;
    }
}
