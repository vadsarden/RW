using UnityEngine;

public abstract class PartData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
}