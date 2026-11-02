using UnityEngine;

[CreateAssetMenu(fileName = "NewTowerData", menuName = "Tower Defense/Tower Data")]
public class TowerSO : ScriptableObject
{
    #region Variables & Properties
    [field: Header("Display & Prefab")]
    [field: SerializeField] public Sprite Icon { get; private set; }
    [field: SerializeField] public string TowerName { get; private set; } = "Tower";
    [field: SerializeField] public int Cost { get; private set; } = 100;
    [field: SerializeField] public GameObject TowerPrefab { get; private set; }

    [field: Header("Base Combat Stats")]
    [field: SerializeField] public float BaseDamage { get; private set; } = 10f;
    [field: SerializeField] public float Range { get; private set; } = 3.5f;
    [field: SerializeField] public float Rate { get; private set; } = 1f;
    [field: SerializeField] public float CriRate { get; private set; } = 10f;
    [field: SerializeField] public float CriDmg { get; private set; } = 1.5f;
    [field: SerializeField] public float DamagePerLevel { get; private set; } = 2f;
    #endregion
}
