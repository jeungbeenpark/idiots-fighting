using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Timer : MonoBehaviour
{
    [SerializeField] private int ticker = 90;
    [SerializeField] private TMP_Text timerDisplay;

    void Start()
    {
        StartCoroutine(WindDown());
    }

    IEnumerator WindDown()
    {
        timerDisplay.text = ticker.ToString();
        yield return new WaitUntil(() => GameObject.FindGameObjectWithTag("Player1") != null);

        for (int i = ticker; i >= 0; i--)
        {
            timerDisplay.text = i.ToString();
            yield return new WaitForSeconds(1);
        }

        float player1HP = GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health;
        float player2HP = GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health;

        timerDisplay.text = "";
        GameObject.FindGameObjectWithTag(player1HP >= player2HP ? "Player2" : "Player1").GetComponent<IDefeat>().Defeat();
    }
}
