using UnityEngine;
using UnityEngine.UI;

// Тестер на столе: игрок перетаскивает его на деталь или узел робота, показания выводятся на экран.
public class ProbeTool : MonoBehaviour
{
    [SerializeField] private RepairOrder order;
    [SerializeField] private Text screen;

    private Vector3 restPosition;
    private Quaternion restRotation;
    private readonly RaycastHit[] hits = new RaycastHit[32];

    private void Awake()
    {
        restPosition = transform.position;
        restRotation = transform.rotation;
        screen.text = "Тестер\nПеретащи тестер на деталь или на руку робота.";
    }

    public void Measure(Ray ray, bool overUI)
    {
        screen.text = "Тестер\n" + order.Probe(overUI ? null : VisiblePart(ray));
        transform.SetPositionAndRotation(restPosition, restRotation);
    }

    // Ближайший видимый объект под курсором: закрытая крышка не даст замерить батарею за ней.
    private Collider VisiblePart(Ray ray)
    {
        int count = Physics.RaycastNonAlloc(ray, hits, 100f);
        Collider nearest = null;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= distance || !hits[i].collider.TryGetComponent(out Renderer r) || !r.enabled) continue;
            distance = hits[i].distance;
            nearest = hits[i].collider;
        }
        return nearest;
    }
}
