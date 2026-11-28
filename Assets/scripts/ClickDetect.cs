using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ClickDetect : MonoBehaviour
{
    [SerializeField] private LayerMask StopperLayer;
    [SerializeField] private LayerMask ModuleLayer;
    [SerializeField] private LayerMask ColliderLayer;
    [SerializeField] private RepairOrder repairOrder;

    private Camera sceneCamera;
    private Collider held;
    private Rigidbody body;
    private PowerModuleItem battery;
    private ProbeTool probe;
    private Vector3 worldScale;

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

        if (Physics.Raycast(ray, out RaycastHit point, 100f, StopperLayer, QueryTriggerInteraction.Collide))
            held.transform.position = point.point;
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
        held.enabled = false;
        body.useGravity = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        if (module != null && module.TryGetComponent(out ModuleData data))
        {
            Quaternion rotation = data.GrabbedQuartenion;
            if (Quaternion.Dot(rotation, rotation) > 0f) held.transform.rotation = rotation;
        }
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
