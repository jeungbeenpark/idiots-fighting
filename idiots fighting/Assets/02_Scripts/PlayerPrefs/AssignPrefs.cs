using UnityEngine;

public class AssignPrefs : MonoBehaviour
{
    void Start()
    {
        if(!PlayerPrefs.HasKey("Assigned"))
        {
            PlayerPrefs.SetString("Assigned", "Assigned");

            PlayerPrefs.SetString("Player1KeyLeft",     "A");
            PlayerPrefs.SetString("Player1KeyRight",    "D");
            PlayerPrefs.SetString("Player1KeyJump",     "W");
            PlayerPrefs.SetString("Player1KeyDuck",   "S");
            PlayerPrefs.SetString("Player1KeyBlock",    "Q");
            PlayerPrefs.SetString("Player1KeyLight Attack",    "E");
            PlayerPrefs.SetString("Player1KeyHeavy Attack",    "R");
            PlayerPrefs.SetString("Player1KeySpecial",  "F");
            PlayerPrefs.SetString("Player1KeyUltimate", "X");
            PlayerPrefs.SetString("Player1KeyTaunt",    "Z");

            PlayerPrefs.SetString("Player2KeyLeft",     "LeftArrow");
            PlayerPrefs.SetString("Player2KeyRight",    "RightArrow");
            PlayerPrefs.SetString("Player2KeyJump",     "UpArrow");
            PlayerPrefs.SetString("Player2KeyDuck",   "DownArrow");
            PlayerPrefs.SetString("Player2KeyLight Attack",    "K");
            PlayerPrefs.SetString("Player2KeyHeavy Attack",    "J");
            PlayerPrefs.SetString("Player2KeySpecial",  "M");
            PlayerPrefs.SetString("Player2KeyUltimate", "RightCtrl");
            PlayerPrefs.SetString("Player2KeyBlock",    "RightShift");
            PlayerPrefs.SetString("Player2KeyTaunt",    "N");

            PlayerPrefs.SetInt("Resolution", 0);
        }
    }

    int appliedSetting = -1;

    void Update()
    {
        int setting = PlayerPrefs.GetInt("Resolution");
        if (setting == appliedSetting) return;
        appliedSetting = setting;

        ApplyResolution(setting);
    }

    void ApplyResolution(int setting)
    {
        int w = setting switch 
        {   1 => 1280, 
            2 => 720, 
            _ => 1920 
        };

        int h = Mathf.RoundToInt(w * 0.5625f);
        
        Screen.SetResolution(w, h, FullScreenMode.MaximizedWindow);
    }
}
