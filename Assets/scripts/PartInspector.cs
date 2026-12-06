using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PartInspector : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text description;
    [SerializeField] private ClickDetect batteryDrag;
    [SerializeField] private float gap = 12f;

    private Camera sceneCamera;
    private Canvas canvas;
    private RectTransform panelRect;
    private GameObject shown;
    private Renderer shownRenderer;
    private readonly RaycastHit[] hits = new RaycastHit[48];

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
        panelRect = (RectTransform)panel.transform;
        canvas = panel.GetComponentInParent<Canvas>();
        panelRect.pivot = new Vector2(0.5f, 0f);
        panel.SetActive(false);
    }

    private void LateUpdate()
    {
        GameObject part = batteryDrag != null ? batteryDrag.HeldItem : null;
        if (part == null && Mouse.current != null &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            part = VisiblePart(sceneCamera.ScreenPointToRay(Mouse.current.position.ReadValue()));

        if (shown != part)
        {
            shown = part;
            shownRenderer = part != null ? part.GetComponent<Renderer>() : null;
            panel.SetActive(part != null);
            if (part != null) description.text = Describe(part);
        }
        if (shown != null) PlaceNear(shown);
    }

    // Карточка встаёт над деталью и не выходит за край экрана.
    private void PlaceNear(GameObject part)
    {
        Bounds bounds = shownRenderer != null ? shownRenderer.bounds : new Bounds(part.transform.position, Vector3.zero);
        Vector3 top = sceneCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
        if (top.z < 0f) return;

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        Vector2 size = panelRect.rect.size * scale;
        Vector2 point = new Vector2(top.x, top.y + gap * scale);

        // Если сверху не помещается, карточка уходит под деталь.
        if (point.y + size.y > Screen.height)
        {
            Vector3 bottom = sceneCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            point.y = bottom.y - gap * scale - size.y;
        }
        point.x = Mathf.Clamp(point.x, size.x * 0.5f, Screen.width - size.x * 0.5f);
        point.y = Mathf.Clamp(point.y, 0f, Screen.height - size.y);
        panelRect.position = point;
    }

    private GameObject VisiblePart(Ray ray)
    {
        int count = Physics.RaycastNonAlloc(ray, hits, 100f);
        float nearest = float.PositiveInfinity;
        GameObject visible = null;
        for (int i = 0; i < count; i++)
        {
            Collider collider = hits[i].collider;
            if (hits[i].distance >= nearest || !collider.TryGetComponent(out Renderer renderer) || !renderer.enabled)
                continue;
            nearest = hits[i].distance;
            visible = collider.gameObject;
        }
        if (visible == null) return null;
        if (visible.TryGetComponent(out PowerModuleItem _)) return visible;
        if (visible.TryGetComponent(out CoolerItem _)) return visible;
        if (visible.TryGetComponent(out ProbeTool _)) return visible;
        if (visible.TryGetComponent(out DriveItem _)) return visible;
        return null;
    }

    // Подсказка работает как блокнот: показывает только то, что игрок уже узнал тестером.
    private string Describe(GameObject part)
    {
        if (part.TryGetComponent(out PowerModuleItem module))
        {
            BatteryData b = module.data;
            if (!module.IsMeasured) return "Батарея - не проверена\nПриложи тестер, чтобы узнать заряд и рабочий груз.";
            return $"Батарея - проверена\nЗаряд {b.capacityWh} Вт*ч - груз {b.minKg}-{b.maxKg} кг";
        }
        if (part.TryGetComponent(out CoolerItem cooler))
        {
            CoolerData c = cooler.data;
            if (!cooler.IsMeasured) return "Охладитель - не проверен\nПриложи тестер, чтобы узнать отвод тепла и расход.";
            return $"Охладитель - проверен\nОтвод {c.coolingPerLift} °C - расход {c.whPerLift} Вт*ч за подъём";
        }
        if (part.TryGetComponent(out DriveItem drive))
        {
            DriveData d = drive.data;
            if (!drive.IsMeasured) return "Привод - не проверен\nПриложи тестер, чтобы узнать потери.";
            return $"Привод - проверен\nПотери +{d.extraWhPerLift} Вт*ч и +{d.extraHeatPerLift} °C за подъём";
        }
        return "Тестер\nПеретащи тестер на деталь или на руку робота.";
    }
}
