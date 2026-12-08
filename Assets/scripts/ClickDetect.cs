using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ClickDetect : MonoBehaviour
{
    [SerializeField] private LayerMask ModuleLayer;
    [SerializeField] private LayerMask ColliderLayer;
    [SerializeField] private RepairOrder repairOrder;

    [Header("Перенос детали (координаты вида спереди)")]
    [SerializeField] private float dragDepth = -1f;
    [SerializeField] private Vector2 dragMin = new Vector2(-2.3f, 0.05f);
    [SerializeField] private Vector2 dragMax = new Vector2(2.3f, 2.95f);
    [Tooltip("Высота поверхности стола: верх коллайдера Workbench.")]
    [SerializeField] private float tableTopY = 0.15f;
    [Tooltip("Зазор между столом и низом детали, чтобы она не клипалась в столешницу.")]
    [SerializeField] private float tableMargin = 0.01f;

    private Camera sceneCamera;
    private Collider held;
    private Rigidbody body;
    private PowerModuleItem battery;
    private ProbeTool probe;
    private Vector3 worldScale;
    private float grabFloorY;

    public GameObject HeldItem => held == null ? null : held.gameObject;
    public bool IsDragging => held != null;
    private bool ViewingRear => repairOrder != null && repairOrder.RearView;

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Ray ray = sceneCamera.ScreenPointToRay(mouse.position.ReadValue());
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (!IsDragging)
        {
            if (!overUI && mouse.leftButton.wasPressedThisFrame) TryPickUp(ray);
            return;
        }

        if (TryGetDragPoint(ray, out Vector3 point))
            held.transform.position = point;
        if (!mouse.leftButton.isPressed)
            Release(ray, overUI);
    }

    private void TryPickUp(Ray ray)
    {
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, ModuleLayer)) return;
        Collider candidate = hit.collider;
        if (!candidate.TryGetComponent(out Rigidbody candidateBody)) return;
        candidate.TryGetComponent(out PowerModuleItem module);
        candidate.TryGetComponent(out ProbeTool tool);

        if (module != null)
        {
            if (!module.CanBePickedUp || (module.IsInstalled && ViewingRear)) return;
            module.BeginMove();
        }
        else if (tool == null && !repairOrder.TryTakePart(candidate)) return;

        held = candidate;
        body = candidateBody;
        battery = module;
        probe = tool;
        worldScale = held.transform.lossyScale;
        body.useGravity = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        if (module != null && module.TryGetComponent(out ModuleData data))
        {
            Quaternion rotation = data.GrabbedQuartenion;
            if (Quaternion.Dot(rotation, rotation) > 0f) held.transform.rotation = rotation;
        }

        // Нижняя точка коллайдера остаётся над столешницей независимо от размера и
        // ориентации детали в руках. Bounds читается до отключения коллайдера.
        Physics.SyncTransforms();
        float bottomOffset = held.transform.position.y - held.bounds.min.y;
        grabFloorY = tableTopY + bottomOffset + tableMargin;
        held.enabled = false;
    }

    private void Release(Ray ray, bool overUI)
    {
        bool installed;
        if (battery != null)
            installed = !overUI && TryInstallBattery(ray);
        else if (probe != null)
        {
            probe.Measure(ray, overUI);
            installed = true;
        }
        else
            installed = repairOrder.ReleasePart(held, ray, overUI);

        body.constraints = installed ? RigidbodyConstraints.FreezeAll : RigidbodyConstraints.None;
        body.useGravity = !installed;
        RestoreWorldScale(held.transform, worldScale);
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        held.enabled = true;
        held = null;
        body = null;
        battery = null;
        probe = null;
    }

    private bool TryInstallBattery(Ray ray)
    {
        if (ViewingRear || !battery.CanInstall || !Physics.Raycast(ray, out RaycastHit hit, 100f, ColliderLayer)
            || !hit.collider.TryGetComponent(out ColliderData slot)
            || !held.TryGetComponent(out ModuleData data) || data.ModuleType != slot.ColliderType)
            return false;

        // Батарея встаёт в отсек так же, как стоит в роботе с начала заказа.
        held.transform.SetPositionAndRotation(hit.transform.position, hit.transform.rotation);
        battery.Install();
        return true;
    }

    // Точка под курсором на плоскости z = dragDepth, ограниченная прямоугольником dragMin..dragMax.
    // Вид сзади - это поворот на 180° вокруг робота, поэтому луч переводится в координаты
    // вида спереди, а найденная точка возвращается обратно.
    private bool TryGetDragPoint(Ray ray, out Vector3 point)
    {
        Vector3 pivot = repairOrder != null ? repairOrder.ViewPivot : Vector3.zero;
        Quaternion turn = repairOrder != null ? repairOrder.ViewTurn : Quaternion.identity;
        Quaternion back = Quaternion.Inverse(turn);

        Vector3 origin = pivot + back * (ray.origin - pivot);
        Vector3 direction = back * ray.direction;
        point = Vector3.zero;
        if (Mathf.Abs(direction.z) < 0.0001f) return false;

        float distance = (dragDepth - origin.z) / direction.z;
        if (distance < 0f) return false;

        Vector3 local = origin + direction * distance;
        local.x = Mathf.Clamp(local.x, dragMin.x, dragMax.x);
        local.y = Mathf.Clamp(local.y, Mathf.Max(dragMin.y, grabFloorY), dragMax.y);
        local.z = dragDepth;
        point = pivot + turn * (local - pivot);
        return true;
    }

    private static void RestoreWorldScale(Transform target, Vector3 scale)
    {
        Vector3 parent = target.parent != null ? target.parent.lossyScale : Vector3.one;
        target.localScale = new Vector3(SafeDivide(scale.x, parent.x), SafeDivide(scale.y, parent.y), SafeDivide(scale.z, parent.z));
    }

    private static float SafeDivide(float value, float divisor)
    {
        return Mathf.Abs(divisor) < 0.0001f ? value : value / divisor;
    }
}
