using UnityEngine;

// Перемешивает детали на столе при старте заказа.
// Внешне они одинаковые, поэтому какая из них какая, видно только тестером.
public class PartShuffle : MonoBehaviour
{
    // Пустые списки по умолчанию: если в сцене список не заполнен, перемешивать просто нечего.
    [SerializeField] private PowerModuleItem[] batteries = new PowerModuleItem[0];
    [SerializeField] private CoolerItem[] coolers = new CoolerItem[0];
    [SerializeField] private DriveItem[] drives = new DriveItem[0];

    private void Awake()
    {
        BatteryData[] batteryData = new BatteryData[batteries.Length];
        for (int i = 0; i < batteries.Length; i++) batteryData[i] = batteries[i].data;
        Shuffle(batteryData);
        for (int i = 0; i < batteries.Length; i++) batteries[i].data = batteryData[i];

        CoolerData[] coolerData = new CoolerData[coolers.Length];
        for (int i = 0; i < coolers.Length; i++) coolerData[i] = coolers[i].data;
        Shuffle(coolerData);
        for (int i = 0; i < coolers.Length; i++) coolers[i].data = coolerData[i];

        DriveData[] driveData = new DriveData[drives.Length];
        for (int i = 0; i < drives.Length; i++) driveData[i] = drives[i].data;
        Shuffle(driveData);
        for (int i = 0; i < drives.Length; i++) drives[i].data = driveData[i];
    }

    private static void Shuffle<T>(T[] items)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
