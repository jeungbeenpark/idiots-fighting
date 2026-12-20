using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.Animations;
using TMPro;

public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private List<GameObject> players;

    [SerializeField] private float spawnDistance = 5;

    [SerializeField] private Animator player1Cutscene;
    [SerializeField] private Animator player2Cutscene;

    [SerializeField] private List<TMP_Text> player1Texts;
    [SerializeField] private List<TMP_Text> player2Texts;

    private Animator anim;

    public int currentPlayer1 = 0;
    public int currentPlayer2 = 1;

    void Start()
    {
        currentPlayer1 = FighterController.currentPlayer1;
        currentPlayer2 = FighterController.currentPlayer2;

        anim = GetComponent<Animator>();
        StartCoroutine(IntroCutscene());

        // to make modular, use switch case i guess
        foreach (TMP_Text player1Text in player1Texts)
        {
            player1Text.text = currentPlayer1 switch
            {
                0 => "LUKITROLLER LUKITROLLER",
                1 => "JEUNG JEUNG JEUNG",
                _ => ""
            };
        }
        
        foreach (TMP_Text player2Text in player2Texts)
        {
            player2Text.text = currentPlayer2 switch
            {
                0 => "LUKITROLLER LUKITROLLER",
                1 => "JEUNG JEUNG JEUNG",
                _ => ""
            };
        }

        player1Cutscene.Play(currentPlayer1.ToString());
        player2Cutscene.Play(currentPlayer2.ToString());
    }

    void Update()
    {
        
    }

    private IEnumerator IntroCutscene()
    {
        yield return new WaitForSeconds(anim.GetCurrentAnimatorClipInfo(0)[0].clip.length);

        GameObject player1;
        GameObject player2;

        player1 = Instantiate(players[currentPlayer1], new Vector3(-spawnDistance, 0, 0), Quaternion.identity);
        player1.tag = "Player1";
        player2 = Instantiate(players[currentPlayer2], new Vector3(spawnDistance, 0, 0), Quaternion.identity);
        player2.tag = "Player2";
    }
}
