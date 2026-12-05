using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Включает Outline у детали под курсором, у предыдущей выключает. Цвет настроен в инспекторе.
// Пока держишь деталь, светится и слот, куда её ставить.
public class HoverOutline : MonoBehaviour
{
    [SerializeField] private ClickDetect drag;

    private Camera sceneCamera;
    private Outline current;
    private Outline currentSlot;
    private readonly RaycastHit[] hits = new RaycastHit[48];

    private void Awake()
    {
        sceneCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        GameObject held = drag != null ? drag.HeldItem : null;
        Outline target = held != null ? held.GetComponent<Outline>() : null;
        Outline slot = held != null ? SlotFor(held) : null;

        if (target == null && Mouse.current != null && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            target = VisibleOutline(sceneCamera.ScreenPointToRay(Mouse.current.position.ReadValue()));

        if (target != current)
        {
            if (current != null) current.enabled = false;
            current = target;
            if (current != null) current.enabled = true;
        }

        if (slot != currentSlot)
        {
            if (currentSlot != null) currentSlot.enabled = false;
            currentSlot = slot;
            if (currentSlot != null) currentSlot.enabled = true;
        }
    }

    private static Outline SlotFor(GameObject held)
    {
        if (held.TryGetComponent(out PowerModuleItem battery)) return battery.SlotOutline;
        if (held.TryGetComponent(out CoolerItem cooler)) return cooler.SlotOutline;
        if (held.TryGetComponent(out DriveItem drive)) return drive.SlotOutline;
        return null;
    }

    private Outline VisibleOutline(Ray ray)
    {
        int count = Physics.RaycastNonAlloc(ray, hits, 100f);
        float nearest = float.PositiveInfinity;
        Outline visible = null;
        for (int i = 0; i < count; i++)
        {
            Collider collider = hits[i].collider;
            if (hits[i].distance >= nearest || !collider.TryGetComponent(out Renderer renderer) || !renderer.enabled)
                continue;
            if (!collider.TryGetComponent(out Outline outline)) continue;
            nearest = hits[i].distance;
            visible = outline;
        }
        return visible;
    }
}
