using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class PauseScreen : MonoBehaviour
{
    [SerializeField] private GameObject pauseScreen;
    private bool isPaused = false;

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
        if (keyPressed(out KeyControl pressedKey))
        {
            if(pressedKey.keyCode == Key.Escape && GameObject.FindGameObjectWithTag("Player1") != null && !(GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health <= 0 || GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health <= 0))
            {
                isPaused = !isPaused;
                pauseScreen.SetActive(isPaused);
                Time.timeScale = isPaused ? 0f : 1f;
            }
            else
            {
                Time.timeScale = 1f;
            }
        }
    }
}
