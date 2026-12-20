using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class Endscreen : MonoBehaviour
{
    [SerializeField] private SpriteRenderer model;
    [SerializeField] private List<Sprite> winnerSprites;
    [SerializeField] private TMP_Text winText;

    void Awake()
    {
        if(GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health <= 0)
        {
            winText.text = "PLAYER 2 WINS";
            model.sprite = winnerSprites[FighterController.currentPlayer2];
        }
        else if(GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health <= 0)
        {
            winText.text = "PLAYER 1 WINS";
            model.sprite = winnerSprites[FighterController.currentPlayer1];
        }
    }
}
