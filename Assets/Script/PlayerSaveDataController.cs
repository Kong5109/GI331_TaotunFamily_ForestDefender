using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class TowerSaveEntry
{
    public string TowerId;
    public int Level;
}

[Serializable]
public class PlayerSaveData
{
    public int Gem;
    public bool HasDoubleGem;
    public List<TowerSaveEntry> TowerLevels = new();
}

/// <summary>
/// Persistent Singleton managing Meta Progression data (Gems & Tower Levels) via JSON in local storage.
/// </summary>
public class PlayerSaveDataController : MonoBehaviour
{
    #region Variables & Properties
    public static PlayerSaveDataController Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<PlayerSaveDataController>();
                if (instance == null)
                {
                    GameObject controllerObject = new GameObject(nameof(PlayerSaveDataController));
                    instance = controllerObject.AddComponent<PlayerSaveDataController>();
                }
            }
            return instance;
        }
    }

    public static bool HasInstance => instance != null;

    [field: Header("Meta Upgrade Catalog")]
    [field: SerializeField] public List<TowerMetaUpgradeSO> TowerUpgrades { get; private set; } = new();

    public int Gem => saveData != null ? saveData.Gem : MinValue;
    public bool HasDoubleGem => saveData != null && saveData.HasDoubleGem;

    public event Action<int> OnGemChanged;
    public event Action<bool> OnDoubleGemChanged;
    public event Action<string, int> OnTowerLevelChanged;

    private const string SaveFileName = "player_save.json";
    private const int MinValue = 0;
    private const int LevelStep = 1;

    private static PlayerSaveDataController instance;

    private readonly Dictionary<string, int> towerLevelLookup = new();
    private PlayerSaveData saveData = new();
    private string saveFilePath;
    #endregion

    #region Unity Lifecycle Methods
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        saveFilePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        LoadData();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveData();
        }
    }

    private void OnApplicationQuit()
    {
        SaveData();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    #endregion

    #region Public Methods
    public void AddGem(int amount)
    {
        if (amount <= MinValue) return;

        EnsureDataLoaded();
        saveData.Gem += amount;
        SaveData();
        OnGemChanged?.Invoke(saveData.Gem);
    }

    public bool TrySpendGem(int amount)
    {
        if (amount <= MinValue) return false;

        EnsureDataLoaded();
        if (saveData.Gem < amount) return false;

        saveData.Gem -= amount;
        SaveData();
        OnGemChanged?.Invoke(saveData.Gem);
        return true;
    }

    public void UnlockDoubleGem()
    {
        EnsureDataLoaded();
        if (saveData.HasDoubleGem) return;

        saveData.HasDoubleGem = true;
        SaveData();
        OnDoubleGemChanged?.Invoke(true);
    }

    public int GetTowerLevel(TowerSO tower)
    {
        if (tower == null) return MinValue;

        return GetTowerLevel(tower.name);
    }

    public int GetTowerLevel(string towerId)
    {
        if (string.IsNullOrEmpty(towerId)) return MinValue;

        EnsureDataLoaded();
        return towerLevelLookup.TryGetValue(towerId, out int level) ? level : MinValue;
    }

    public float GetTowerDamageBonusPercent(TowerSO tower)
    {
        if (tower == null) return MinValue;

        TowerMetaUpgradeSO upgradeData = FindUpgradeData(tower.name);
        if (upgradeData == null) return MinValue;

        return upgradeData.GetDamageBonusPercent(GetTowerLevel(tower.name));
    }

    public bool TryUpgradeTower(TowerMetaUpgradeSO upgradeData)
    {
        if (upgradeData == null || string.IsNullOrEmpty(upgradeData.TowerId)) return false;

        EnsureDataLoaded();
        string towerId = upgradeData.TowerId;
        int currentLevel = GetTowerLevel(towerId);

        if (upgradeData.IsMaxLevel(currentLevel)) return false;

        int upgradeCost = upgradeData.GetUpgradeCost(currentLevel);
        if (saveData.Gem < upgradeCost) return false;

        saveData.Gem -= upgradeCost;
        int newLevel = currentLevel + LevelStep;
        SetTowerLevelInternal(towerId, newLevel);

        SaveData();
        OnGemChanged?.Invoke(saveData.Gem);
        OnTowerLevelChanged?.Invoke(towerId, newLevel);
        return true;
    }

    public bool HasAnyAffordableUpgrade()
    {
        EnsureDataLoaded();
        int currentGem = saveData.Gem;

        for (int i = 0; i < TowerUpgrades.Count; i++)
        {
            TowerMetaUpgradeSO upgradeData = TowerUpgrades[i];
            if (upgradeData == null || string.IsNullOrEmpty(upgradeData.TowerId)) continue;

            int currentLevel = GetTowerLevel(upgradeData.TowerId);
            if (upgradeData.IsMaxLevel(currentLevel)) continue;

            if (currentGem >= upgradeData.GetUpgradeCost(currentLevel))
            {
                return true;
            }
        }

        return false;
    }

    public void SaveData()
    {
        if (string.IsNullOrEmpty(saveFilePath))
        {
            saveFilePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        }

        EnsureDataLoaded();
        string json = JsonUtility.ToJson(saveData, true);
        File.WriteAllText(saveFilePath, json);
    }

    public void LoadData()
    {
        if (string.IsNullOrEmpty(saveFilePath))
        {
            saveFilePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        }

        if (File.Exists(saveFilePath))
        {
            try
            {
                string json = File.ReadAllText(saveFilePath);
                PlayerSaveData loaded = JsonUtility.FromJson<PlayerSaveData>(json);
                saveData = loaded ?? new PlayerSaveData();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"Failed to load save data, resetting to defaults: {ex.Message}");
                saveData = new PlayerSaveData();
            }
        }
        else
        {
            saveData = new PlayerSaveData();
        }

        if (saveData.TowerLevels == null)
        {
            saveData.TowerLevels = new List<TowerSaveEntry>();
        }

        saveData.Gem = Mathf.Max(MinValue, saveData.Gem);
        RebuildLookup();
    }

    public void ResetData()
    {
        saveData = new PlayerSaveData();
        towerLevelLookup.Clear();
        SaveData();
        OnGemChanged?.Invoke(saveData.Gem);
        OnDoubleGemChanged?.Invoke(false);
    }
    #endregion

    #region Private Methods
    private void EnsureDataLoaded()
    {
        if (saveData == null)
        {
            LoadData();
        }
    }

    private void RebuildLookup()
    {
        towerLevelLookup.Clear();
        for (int i = 0; i < saveData.TowerLevels.Count; i++)
        {
            TowerSaveEntry entry = saveData.TowerLevels[i];
            if (entry == null || string.IsNullOrEmpty(entry.TowerId)) continue;

            towerLevelLookup[entry.TowerId] = Mathf.Max(MinValue, entry.Level);
        }
    }

    private void SetTowerLevelInternal(string towerId, int newLevel)
    {
        int clampedLevel = Mathf.Max(MinValue, newLevel);
        towerLevelLookup[towerId] = clampedLevel;

        for (int i = 0; i < saveData.TowerLevels.Count; i++)
        {
            if (saveData.TowerLevels[i].TowerId == towerId)
            {
                saveData.TowerLevels[i].Level = clampedLevel;
                return;
            }
        }

        saveData.TowerLevels.Add(new TowerSaveEntry
        {
            TowerId = towerId,
            Level = clampedLevel
        });
    }

    private TowerMetaUpgradeSO FindUpgradeData(string towerId)
    {
        for (int i = 0; i < TowerUpgrades.Count; i++)
        {
            TowerMetaUpgradeSO upgrade = TowerUpgrades[i];
            if (upgrade != null && upgrade.TowerId == towerId)
            {
                return upgrade;
            }
        }

        return null;
    }
    #endregion
}
