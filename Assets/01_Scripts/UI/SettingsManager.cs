using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
public class SettingsManager : MonoBehaviour
{
    public GameObject voiceBTN, musicBTN, hapticBTN;
    [System.Serializable]
    public class ButtonSpritePair
    {
        public Button button; // Buton referansý
        public Sprite greenSprite; // Yeþil sprite
        public Sprite redSprite; // Kýrmýzý sprite
        [HideInInspector] public bool isGreen = true; // Baþlangýçta yeþil mi?
        [HideInInspector] public string buttonKey; // PlayerPrefs için anahtar
        public UnityEvent onClickEvent; // Butona týklandýðýnda çaðrýlacak olay
    }

    public List<ButtonSpritePair> buttonSpritePairs; // Buton-sprite çiftlerinin listesi
    private void Awake()
    {
        //VoiceSettings();
        //MusicSettings();
        //HapticSettings();
    }
    void Start()
    {
        foreach (var pair in buttonSpritePairs)
        {
            // PlayerPrefs anahtarýný oluþtur
            pair.buttonKey = "ButtonState_" + pair.button.name;
            if (!PlayerPrefs.HasKey(pair.buttonKey))
            {
                PlayerPrefs.SetInt(pair.buttonKey, 1);
            }

            //Debug.Log("pp " + pair.buttonKey);
            // PlayerPrefs'ten durumu yükle ve sprite'ý ayarla
            pair.isGreen = PlayerPrefs.GetInt(pair.buttonKey, 1) == 1;
            pair.button.image.sprite = pair.isGreen ? pair.greenSprite : pair.redSprite;

            // Her buton için týklama olayýný dinleyiciye ekle
            pair.button.onClick.AddListener(() => ToggleSprite(pair));
        }
        VoiceSettings();
        MusicSettings();
        HapticSettings();
    }


    void ToggleSprite(ButtonSpritePair pair)
    {
        if (pair.isGreen)
        {
            pair.button.image.sprite = pair.redSprite; // Kýrmýzý sprite'a geç
            PlayerPrefs.SetInt(pair.buttonKey, 0); // Durumu kaydet
        }
        else
        {
            pair.button.image.sprite = pair.greenSprite; // Yeþil sprite'a geç
            PlayerPrefs.SetInt(pair.buttonKey, 1); // Durumu kaydet
        }
        pair.isGreen = !pair.isGreen; // Durumu tersine çevir

        pair.onClickEvent.Invoke(); // Butona týklandýðýnda çaðrýlacak olayý tetikle
    }

    public void VoiceSettings()
    {
        if (PlayerPrefs.GetInt("ButtonState_" + voiceBTN.name) == 1)
        {
            VoiceManager.Instance.UnMuteAudio();
        }
        else
        {
            VoiceManager.Instance.MuteAudio();
        }

    }
    public void MusicSettings()
    {
        if (PlayerPrefs.GetInt("ButtonState_" + musicBTN.name) == 1)
        {
            VoiceManager.Instance.UnMuteMusic();
        }
        else
        {
            VoiceManager.Instance.MuteMusic();
        }
    }
    public void HapticSettings()
    {
        if (PlayerPrefs.GetInt("ButtonState_" + hapticBTN.name) == 1)
        {
            HapticManager.Instance.SetActive(true);
        }
        else
        {
            HapticManager.Instance.SetActive(false);
        }
    }
}
