using UnityEngine;

[CreateAssetMenu(fileName = "NewBuffData", menuName = "Tower Defense/Buff Data")]
public class BuffSO : ScriptableObject
{
    #region Variables & Properties
    [field: Header("Display & Shop Info")]
    [field: SerializeField] public Sprite Icon { get; private set; }
    [field: SerializeField] public string Name { get; private set; } = "Buff";
    [field: SerializeField] public int Cost { get; private set; } = 100;

    [field: Header("Global Stat Modifiers (%) & Economy")]
    [field: SerializeField] public float Damage { get; private set; }
    [field: SerializeField] public float Range { get; private set; }
    [field: SerializeField] public float Rate { get; private set; }
    [field: SerializeField] public float CriRate { get; private set; }
    [field: SerializeField] public float CriDmg { get; private set; }
    [field: SerializeField] public float GoldPerSec { get; private set; }
    #endregion
}
