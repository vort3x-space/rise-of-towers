using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    internal bool isGameStart;
    private void Awake()
    {   
        if (Instance == null) { Instance = this; }
        else { Destroy(this); }
        Application.targetFrameRate = 60;
        isGameStart = false;
    }

    public void StartGame() //Calling from play button
    {
        isGameStart=true;
        UIManager.Instance.OpenCloseUIElements(false); // will closeui elements expect gameplay panel
    }
   
}
