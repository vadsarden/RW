using UnityEngine;

// Ненавязчивое движение камеры, головы и индикатора в главном меню.
public class MenuIdleAnimator : MonoBehaviour
{
    [SerializeField] private Transform menuCamera;
    [SerializeField] private Transform robotHead;
    [SerializeField] private Light indicator;
    [SerializeField] private float cameraPositionAmount = 0.035f;
    [SerializeField] private float cameraRotationAmount = 0.18f;

    private Vector3 cameraPosition;
    private Quaternion cameraRotation;
    private Quaternion headRotation;
    private float indicatorIntensity;

    private void Start()
    {
        if (menuCamera != null)
        {
            cameraPosition = menuCamera.position;
            cameraRotation = menuCamera.rotation;
        }
        if (robotHead != null) headRotation = robotHead.localRotation;
        if (indicator != null) indicatorIntensity = indicator.intensity;
    }

    private void Update()
    {
        float t = Time.unscaledTime;
        if (menuCamera != null)
        {
            menuCamera.position = cameraPosition + menuCamera.right * (Mathf.Sin(t * 0.22f) * cameraPositionAmount)
                + menuCamera.up * (Mathf.Sin(t * 0.17f) * cameraPositionAmount * 0.5f);
            menuCamera.rotation = cameraRotation * Quaternion.Euler(
                Mathf.Sin(t * 0.19f) * cameraRotationAmount,
                Mathf.Sin(t * 0.14f) * cameraRotationAmount, 0f);
        }
        if (robotHead != null)
            robotHead.localRotation = headRotation * Quaternion.Euler(0f, Mathf.Sin(t * 0.38f) * 5f, 0f);
        if (indicator != null)
            indicator.intensity = indicatorIntensity * Mathf.Lerp(0.7f, 1.15f, (Mathf.Sin(t * 2.2f) + 1f) * 0.5f);
    }
}
