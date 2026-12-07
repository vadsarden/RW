using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Обучение первых двух заказов: панель по центру экрана с текстом текущего шага.
// Шаг сменяется кнопкой "Понятно" или сам, когда игрок выполнил нужное действие.
public class TutorialHints : MonoBehaviour
{
    public enum Step
    {
        Intro,          // прочитать заказ
        Probe,          // научиться мерить тестером
        ProbeDone,      // замер получился, проверить остальные
        Cover,          // снять крышку и поставить батарею
        Run,            // закрыть крышку и запустить испытание
        RearIntro,      // заказ 2: два слота
        RearView,       // переключить вид
        Cooler,         // поставить охладитель
        Finish,         // всё готово, запускай
        Done
    }

    private static readonly Dictionary<Step, string> FirstOrder = new Dictionary<Step, string>
    {
        { Step.Intro, "Добро пожаловать в мастерскую. На столе стоит робот, который нужно починить. Справа вверху указано задание: что именно нужно сделать.\n\nВнизу экрана будут появляться подсказки - обращай на них внимание." },
        { Step.Probe, "У каждой детали есть свои характеристики, которые отображаются при наведении на неё. Если характеристики детали не известны, нужно просканировать их тестером. Для этого возьми тестер (зажми левую кнопку мыши), потяни его к детали, наведи на неё и отпусти." },
        { Step.ProbeDone, "Готово. Характеристики детали теперь видны прямо возле неё. Так же проверь остальные детали на столе - они выглядят одинаково, но внутри разные." },
        { Step.Cover, "Нашёл подходящую батарею? Кликни по крышке на роботе, чтобы снять её. Под ней - слот. Перетащи туда нужную батарею." },
        { Step.Run, "Осталось проверить работу. Верни крышку на место и нажми кнопку запуска испытания. Если выбрал правильно - робот пройдёт тест." }
    };

    private static readonly Dictionary<Step, string> SecondOrder = new Dictionary<Step, string>
    {
        { Step.RearIntro, "Этот робот сложнее. Теперь слотов два: батарея ставится спереди, а охладитель - сзади. Охладитель нужен, чтобы робот не перегрелся во время работы." },
        { Step.RearView, "Чтобы добраться до задней панели, переключи вид кнопкой в правом углу экрана. Так ты увидишь робота сзади." },
        { Step.Cooler, "Сними заднюю крышку, проверь охладители тестером и установи подходящий. Спереди всё как в прошлый раз: измерь и поставь батарею." },
        { Step.Finish, "Теперь ты знаешь всё, что нужно. Закрой обе крышки и запусти испытание. Дальше заказы будешь выполнять сам." }
    };

    private Dictionary<Step, string> texts;
    private Step step;
    private GameObject root;
    private Text label;
    private Button nextButton;
    private bool secondOrder;

    // Обучение собирается из кода, чтобы не держать лишние объекты в каждой сцене.
    public void Begin(Canvas canvas, bool rearOrder)
    {
        secondOrder = rearOrder;
        texts = rearOrder ? SecondOrder : FirstOrder;
        step = rearOrder ? Step.RearIntro : Step.Intro;
        Build(canvas);
        Show();
    }

    public void OnPartMeasured()
    {
        if (step == Step.Probe) Advance(Step.ProbeDone);
    }

    public void OnBatteryInstalled()
    {
        if (step == Step.Cover) Advance(Step.Run);
    }

    public void OnViewSwitched()
    {
        if (step == Step.RearView) Advance(Step.Cooler);
    }

    public void OnCoolerInstalled()
    {
        if (step == Step.Cooler) Advance(Step.Finish);
    }

    public void OnTestStarted()
    {
        if (step == Step.Run || step == Step.Finish) Advance(Step.Done);
    }

    // Кнопка "Понятно": на шагах-объяснениях переходит к следующему,
    // на шагах с действием просто прячет окно, чтобы оно не мешало.
    // Следующая подсказка всё равно появится, когда игрок выполнит действие.
    private void NextStep()
    {
        switch (step)
        {
            case Step.Intro: Advance(Step.Probe); break;
            case Step.ProbeDone: Advance(Step.Cover); break;
            case Step.RearIntro: Advance(Step.RearView); break;
            default: root.SetActive(false); break;
        }
    }

    private void Advance(Step next)
    {
        step = next;
        Show();
    }

    private void Show()
    {
        if (root == null) return;
        if (!texts.TryGetValue(step, out string text))
        {
            root.SetActive(false);
            return;
        }
        root.SetActive(true);
        label.text = text;
    }

    // ---------- Сборка панели ----------

    private void Build(Canvas canvas)
    {
        root = Panel(canvas.transform, new Vector2(620f, 200f), new Vector2(0f, 40f));
        label = Label(root.transform, 18, TextAnchor.MiddleCenter);
        nextButton = NextButton(root.transform);
        // Подсказка рисуется поверх остальных панелей и первой принимает клики.
        root.transform.SetAsLastSibling();
        root.SetActive(false);
    }

    private static GameObject Panel(Transform parent, Vector2 size, Vector2 offset)
    {
        GameObject panel = new GameObject("TutorialPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)panel.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.08f, 0.12f, 0.16f, 0.92f);
        // Панель забирает клики себе, чтобы сквозь текст нельзя было взять деталь или крышку.
        background.raycastTarget = true;
        return panel;
    }

    private static Text Label(Transform parent, int fontSize, TextAnchor anchor)
    {
        GameObject item = new GameObject("Text", typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)item.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(18f, 44f);
        rect.offsetMax = new Vector2(-18f, -14f);
        Text text = item.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private Button NextButton(Transform parent)
    {
        GameObject item = new GameObject("GotItButton", typeof(RectTransform), typeof(Image), typeof(Button));
        item.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)item.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(150f, 30f);
        rect.anchoredPosition = new Vector2(0f, 10f);
        item.GetComponent<Image>().color = new Color(0.18f, 0.26f, 0.32f, 1f);

        Text caption = Label(item.transform, 15, TextAnchor.MiddleCenter);
        RectTransform captionRect = (RectTransform)caption.transform;
        captionRect.offsetMin = Vector2.zero;
        captionRect.offsetMax = Vector2.zero;
        caption.text = "Окей";

        Button button = item.GetComponent<Button>();
        button.onClick.AddListener(NextStep);
        return button;
    }
}
