using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using TMPro;

public class KeybindSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject selectionBorder;

    [SerializeField] private Transform p1c1;
    [SerializeField] private Transform p1c2;

    private bool isRegistering = false;
    private string currentKey;
    [SerializeField] private GameObject keybindScreen;
    [SerializeField] private TMP_Text keybindDisplay;

    public static int currentPlayer = 1;

    public void ChangePlayer(int player)
    {
        currentPlayer = player;
    }

    public void RegisterKey(string keyName)
    {
        isRegistering = true;
        keybindScreen.SetActive(true);
        currentKey = keyName;
        keybindDisplay.text = keyName.ToUpper();
    }

    bool keyPressed(out KeyControl pressed)
    {
        pressed = null;
        if (Keyboard.current == null) return false;

        foreach (KeyControl ev in Keyboard.current.allKeys)
        {
            if (ev.wasPressedThisFrame)
            {
                pressed = ev;
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        switch (currentPlayer)
        {
            case 1:
                selectionBorder.transform.position = p1c1.position;
                break;
            case 2:
                selectionBorder.transform.position = p1c2.position;
                break;
        }

        if (isRegistering)
        {   
            if (keyPressed(out KeyControl pressedKey))
            {
                isRegistering = false;
            
                keybindScreen.SetActive(false);
                
                if (pressedKey.keyCode != Key.Escape)
                    PlayerPrefs.SetString("Player" + currentPlayer + "Key" + currentKey, pressedKey.keyCode.ToString());
            }
        }
    }
}
