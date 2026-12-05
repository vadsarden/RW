using UnityEngine;

public class CoolerItem : MonoBehaviour
{
    public CoolerData data;
    [SerializeField] private Outline slotOutline;
    public bool IsMeasured { get; set; }
    public Outline SlotOutline => slotOutline;
}
