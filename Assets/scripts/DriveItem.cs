using UnityEngine;

public class DriveItem : MonoBehaviour
{
    public DriveData data;
    [SerializeField] private Outline slotOutline;
    public bool IsMeasured { get; set; }
    public Outline SlotOutline => slotOutline;
}
