using System;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using DG.Tweening;
using System.Collections.Generic;

[System.Serializable]
public class PlayerData
{
    public string playerName;
    public int gold;
    public int crystal;
    public int currentIcon;
    public int level;

    public List<int> playerIcons;
}

public class LocalDBManager : MonoBehaviour
{
    public static LocalDBManager Instance;

    private static string filePath;
    public PlayerData playerData;

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(this); }else { Destroy(this); }

        filePath = Path.Combine(Application.persistentDataPath, "playerData.json");
       
    }
    private void Start()
    {
        LoadData();
    }
    private void LoadData()
    {
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            playerData = JsonConvert.DeserializeObject<PlayerData>(json);
        }
        else
        {
            CreateDefaultData();
        }

        bool loop = false;
        while (!loop) 
        {
            if (!string.IsNullOrEmpty(GetPlayerName())) 
            {
                loop = true;
                UIManager.Instance.SetAllDatas();
            }
        }
        
    }

    private void CreateDefaultData()
    {
        playerData = new PlayerData()
        {
            playerName = "Player_" + UnityEngine.Random.Range(1000, 99999),
            gold = 0,
            crystal = 0,
            currentIcon = 1,
            level = 1,
        };
        playerData.playerIcons.Add(1);
        SaveData();
    }

    private void SaveData()
    {
        string json = JsonConvert.SerializeObject(playerData, Formatting.Indented);
        File.WriteAllText(filePath, json);
        
        LoadData();
    }

    // Getter Methods
    public string GetPlayerName() => playerData.playerName;
    public int GetGold() => playerData.gold;
    public int GetCrystal() => playerData.crystal;
    public int GetIcon() => playerData.currentIcon;
    public int GetLevel() => playerData.level;

    public List<int> GetIconList() => playerData.playerIcons;
    // Setter Methods
    public void SetPlayerName(string newName)
    {
        playerData.playerName = newName;
        SaveData();
    }

    public void SetGold(int amount)
    {
        playerData.gold = amount;
        SaveData();
    }

    public void SetCrystal(int amount)
    {
        playerData.crystal = amount;
        SaveData();
    }

    public void SetIcon(int newIcon)
    {
        playerData.currentIcon = newIcon;
        SaveData();
    }
    public void AddIcon(int newIcon)
    {
        playerData.playerIcons.Add(newIcon);
        SaveData();
    }

    public void SetLevel(int newLevel)
    {
        playerData.level = newLevel;
        SaveData();
    }
}
