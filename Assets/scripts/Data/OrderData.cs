using UnityEngine;

[CreateAssetMenu(menuName = "Robtail/Order")]
public class OrderData : ScriptableObject
{
    public string title;
    [TextArea(2, 5)] public string brief;

    [Header("Условия испытания")]
    [Min(1)] public int cargoKg = 6;
    [Min(1)] public int lifts = 1;
    public float ambientC = 24;
    public float limitC = 80;
    [Min(0)] public float heatPerLift;

    [Header("Подсказки и итог")]
    public bool tutorial;
    [TextArea(2, 5)] public string failHint;
    [TextArea(2, 5)] public string overheatHint;
    [TextArea(2, 5)] public string successMessage;
    public string nextScene;

    public string Format(string text, float chargeWh = 0f)
    {
        return text.Replace("{kg}", cargoKg.ToString())
                   .Replace("{lifts}", lifts.ToString())
                   .Replace("{limit}", limitC.ToString("F0"))
                   .Replace("{ambient}", ambientC.ToString("F0"))
                   .Replace("{charge}", chargeWh.ToString("F1"));
    }
}
