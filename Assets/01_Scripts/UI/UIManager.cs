using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    public TMP_InputField nameInput;
    public TextMeshProUGUI playerNameEditPanel;

    [Header("Main Menu Info Texts")]
    public TextMeshProUGUI playerNameText;
    public TextMeshProUGUI goldCountText;
    public TextMeshProUGUI crystalCountText;
    public TextMeshProUGUI levelText;
    public Image mainProfileIcon;
    public Image settingsProfileIcon;

    public string playerName;
    public string goldCount;
    public string crystalCount;
    public string levelNumber;
    internal int iconNumber;

    [Header("Data Lists")]
    public List<Sprite> iconSpriteList;

    [Header("Main Menu UI Elements")] // Objects gonan close when game starts
    public List<GameObject> menuObjects;
    private void Awake()
    {
        if (Instance == null) { Instance = this; } else { Destroy(this); }
    }
    void Start()
    {

    }


    public void SetAllDatas()
    {
        playerName = LocalDBManager.Instance.GetPlayerName();
        goldCount = LocalDBManager.Instance.GetGold().ToString();
        crystalCount = LocalDBManager.Instance.GetCrystal().ToString();
        levelNumber = LocalDBManager.Instance.GetLevel().ToString();
        iconNumber = LocalDBManager.Instance.GetIcon();

        playerNameText.text = playerName;
        goldCountText.text = goldCount;
        crystalCountText.text = crystalCount;
        levelText.text = levelNumber;
        mainProfileIcon.sprite = iconSpriteList[iconNumber];

        //Profile Panel
        playerNameEditPanel.text = playerName;
        settingsProfileIcon.sprite = iconSpriteList[iconNumber];
    }
    public void SetPlayerName()
    {
        playerName = nameInput.text;
        LocalDBManager.Instance.SetPlayerName(playerName);
        nameInput.gameObject.SetActive(false);
        playerNameEditPanel.gameObject.SetActive(true);
        //SetAllDatas();
    }

    public void WinGame()
    {

    }
    public void LoseGame()
    {

    }

    public void OpenCloseUIElements(bool active)
    {
        foreach (GameObject obj in menuObjects) 
        { 
          obj.SetActive(active);
        }
    }

    public void RestartLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }

   
}
