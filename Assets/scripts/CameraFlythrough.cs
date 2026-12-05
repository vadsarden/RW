using UnityEngine;

// Пролёт камеры для тизера по нескольким точкам, без управления игроком.
public class CameraFlythrough : MonoBehaviour
{
    [SerializeField] private Transform[] points;
    [SerializeField] private float segmentDuration = 2.4f;

    private float elapsed;
    private int index;

    private void Start()
    {
        if (points.Length > 0) transform.SetPositionAndRotation(points[0].position, points[0].rotation);
    }

    private void Update()
    {
        if (index >= points.Length - 1) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / segmentDuration);
        float smooth = t * t * (3f - 2f * t);
        transform.position = Vector3.Lerp(points[index].position, points[index + 1].position, smooth);
        transform.rotation = Quaternion.Slerp(points[index].rotation, points[index + 1].rotation, smooth);

        if (t >= 1f)
        {
            index++;
            elapsed = 0f;
        }
    }
}
