using UnityEngine;

[CreateAssetMenu(menuName = "Robtail/Battery")]
public class BatteryData : PartData
{
    public int capacityWh;
    public int minKg;
    public int maxKg;
    public int driveWh;
}
