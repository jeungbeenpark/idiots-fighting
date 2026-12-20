using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Timer : MonoBehaviour
{
    private int ticker = 90;
    [SerializeField] private TMP_Text timerDisplay;

    void Start()
    {
        StartCoroutine(WindDown());
    }

    IEnumerator WindDown()
    {
        for (int i = ticker; i < 0; i--)
        {
            yield return new WaitForSeconds(1);
            timerDisplay.text = i.ToString();
        }

        float player1HP = GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health;
        float player2HP = GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health;

        GameObject.FindGameObjectWithTag(player1HP >= player2HP ? "Player2" : "Player1").GetComponent<IDefeat>().Defeat();
    }
}
