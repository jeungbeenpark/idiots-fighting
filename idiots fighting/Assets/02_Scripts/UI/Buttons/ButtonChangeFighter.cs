using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class ButtonChangeFighter : MonoBehaviour
{
    [SerializeField] private GameObject selectionBorder1;
    [SerializeField] private GameObject selectionBorder2;

    [SerializeField] private Transform p1c1;
    [SerializeField] private Transform p1c2;
    [SerializeField] private Transform p2c1;
    [SerializeField] private Transform p2c2;

    [SerializeField] private TMP_Text player1Display;
    [SerializeField] private TMP_Text player2Display;

    public void ChangePlayer1(int player)
    {
        FighterController.currentPlayer1 = player;
    }

    public void ChangePlayer2(int player)
    {
        FighterController.currentPlayer2 = player;
    }

    void Update()
    {
        switch (FighterController.currentPlayer1)
        {
            case 0:
                player1Display.text = "Lukitroller";
                selectionBorder1.transform.position = p1c1.position;
                break;
            default:
                player1Display.text = "Jeung";
                selectionBorder1.transform.position = p1c2.position;
                break;
        }

        switch (FighterController.currentPlayer2)
        {
            case 0:
                player2Display.text = "Lukitroller";
                selectionBorder2.transform.position = p2c1.position;
                break;
            default:
                player2Display.text = "Jeung";
                selectionBorder2.transform.position = p2c2.position;
                break;
        }
    }
}
