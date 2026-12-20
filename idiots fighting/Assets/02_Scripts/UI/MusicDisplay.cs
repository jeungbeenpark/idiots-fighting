using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MusicDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text musicDisplay;

    void Start()
    {
        
    }

    void Update()
    {
        musicDisplay.text = 
        "NOW PLAYING: HIMIKO KIKUCHI - " + MusicClass.currentMusic + "      NOW PLAYING: HIMIKO KIKUCHI - " + MusicClass.currentMusic;
    }
}
