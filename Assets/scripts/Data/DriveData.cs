using UnityEngine;

// Привод руки. Изношенный привод тратит больше заряда и сильнее греется.
[CreateAssetMenu(menuName = "Robtail/Drive")]
public class DriveData : PartData
{
    public int extraWhPerLift;
    public int extraHeatPerLift;
}
