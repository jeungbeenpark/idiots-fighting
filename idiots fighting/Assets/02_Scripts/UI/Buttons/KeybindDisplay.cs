using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class KeybindDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text keybindDisplay;
    [SerializeField] private string pref;

    void Start()
    {
        keybindDisplay = GetComponent<TMP_Text>();
    }

    void Update()
    {
        keybindDisplay.text = PlayerPrefs.GetString("Player" + KeybindSwitcher.currentPlayer + "Key" + pref);
    }
}
