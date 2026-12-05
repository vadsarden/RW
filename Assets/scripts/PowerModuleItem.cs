using UnityEngine;

public class PowerModuleItem : MonoBehaviour
{
    public BatteryData data;
    public bool startsInstalled = false;

    [SerializeField] private ServiceCoverToggle cover;
    [SerializeField] private Outline slotOutline;

    public static PowerModuleItem InstalledModule { get; private set; }

    private bool isInstalled;

    public bool IsInstalled => isInstalled;
    public bool IsMeasured { get; set; }
    public bool CanBePickedUp => !isInstalled || (cover != null && cover.IsFullyOpen);
    public bool CanInstall => cover != null && cover.IsFullyOpen && (InstalledModule == null || InstalledModule == this);
    public Outline SlotOutline => slotOutline;

    private void Awake()
    {
        isInstalled = startsInstalled;
        if (isInstalled)
            InstalledModule = this;
    }

    public void BeginMove()
    {
        if (isInstalled)
        {
            isInstalled = false;
            if (InstalledModule == this)
                InstalledModule = null;
        }
    }

    public void Install()
    {
        isInstalled = true;
        InstalledModule = this;
    }

    private void OnDestroy()
    {
        if (InstalledModule == this) InstalledModule = null;
    }
}
