using UnityEngine;
using UnityEngine.InputSystem;

public class ServiceCoverToggle : MonoBehaviour
{
    [SerializeField] private LayerMask ModuleLayer;
    [SerializeField] private Transform pullPoint;
    [SerializeField] private Transform tableSlot;
    [SerializeField] private float moveSpeed = 6f;

    private Vector3 closedPosition;
    private Quaternion closedRotation;
    private bool isOpen;
    private int step;

    public bool IsFullyOpen => isOpen && step == 2;
    public bool IsClosed => !isOpen && step == 0;

    private void Awake()
    {
        closedPosition = transform.position;
        closedRotation = transform.rotation;
    }

    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryClickCover();
        }

        if (pullPoint == null || tableSlot == null) return;

        if (isOpen && step == 1 && Vector3.Distance(transform.position, pullPoint.position) < 0.05f)
            step = 2;
        else if (!isOpen && step == 1 && Vector3.Distance(transform.position, pullPoint.position) < 0.05f)
            step = 0;

        Vector3 targetPos = closedPosition;
        Quaternion targetRot = closedRotation;

        if (step == 1)
        {
            targetPos = pullPoint.position;
        }
        else if (step == 2)
        {
            targetPos = tableSlot.position;
            targetRot = tableSlot.rotation;
        }

        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * moveSpeed);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, Time.deltaTime * moveSpeed);
    }

    private void TryClickCover()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePos);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f, ModuleLayer) && hit.transform == transform)
        {
            isOpen = !isOpen;
            step = 1;
        }
    }
}
