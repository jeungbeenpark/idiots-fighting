using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class HPDisplay : MonoBehaviour
{
    [SerializeField] private Slider player1HPBar;
    [SerializeField] private Slider player2HPBar;

    [SerializeField] private Slider player1HPAfterimage;
    [SerializeField] private Slider player2HPAfterimage;

    [SerializeField] private TMP_Text player1Name;
    [SerializeField] private TMP_Text player2Name;

    [SerializeField] private SpriteRenderer player1Portrait;
    [SerializeField] private SpriteRenderer player2Portrait;

    [SerializeField] private List<Sprite> criticalSprites;
    [SerializeField] private List<Sprite> neutralSprites;
    [SerializeField] private List<Sprite> gloatSprites;

    [SerializeField] private Sprite skull;

    void Start()
    {
        transform.SetParent(Camera.main.transform);
    }

    private float currentPlayer1HP;
    private float currentPlayer2HP;
    
    private bool loaded = false;
    
    [SerializeField] private GameObject endscreen;

    void Update()
    {
        if(SceneManager.GetSceneAt(SceneManager.loadedSceneCount - 1).name != "Stage")
        {
            Destroy(gameObject);
        }
        GameObject player1 = GameObject.FindGameObjectWithTag("Player1");
        GameObject player2 = GameObject.FindGameObjectWithTag("Player2");

        if(player1 != null && player2 != null)
        {
            if (!loaded)
            {
                float player1MaxHP = player1.GetComponent<HealthInfo>().maxHealth;
                float player2MaxHP = player2.GetComponent<HealthInfo>().maxHealth;

                player1HPBar.maxValue = player1MaxHP;
                player1HPAfterimage.maxValue = player1MaxHP;

                player2HPBar.maxValue = player2MaxHP;
                player2HPAfterimage.maxValue = player2MaxHP;

                player1Name.text = player1.transform.GetChild(0).name;
                player2Name.text = player2.transform.GetChild(0).name;
            }

            float player1HP = player1.GetComponent<HealthInfo>().health;
            float player2HP = player2.GetComponent<HealthInfo>().health;

            float delta = 1f - Mathf.Exp(-3 * Time.deltaTime);

            if(currentPlayer1HP != player1HP)
            {
                player1HPBar.value = player1HP;

                currentPlayer1HP = player1HP;

                player1Portrait.gameObject.transform.parent.gameObject.GetComponent<Animator>().Play("PortraitShake", 0, 0f);
            }

            if(currentPlayer2HP != player2HP)
            {
                player2HPBar.value = player2HP;

                currentPlayer2HP = player2HP;
                player2Portrait.gameObject.transform.parent.gameObject.GetComponent<Animator>().Play("PortraitShake", 0, 0f);
            }

            if(currentPlayer1HP <= 0 || currentPlayer2HP <= 0)
            {
                endscreen.SetActive(true);
            }

            player1HPAfterimage.value = Mathf.Lerp(player1HPAfterimage.value, player1HPBar.value, delta);
            player2HPAfterimage.value = Mathf.Lerp(player2HPAfterimage.value, player2HPBar.value, delta);

            player1Portrait.sprite = (player1HP - player2HP) switch
            {
                var difference when difference > 70 => gloatSprites[FighterController.currentPlayer1],
                var difference when difference < -70 => criticalSprites[FighterController.currentPlayer1],
                _ => neutralSprites[FighterController.currentPlayer1]
            };

            player2Portrait.sprite = (player2HP - player1HP) switch
            {
                var difference when difference > 70  => gloatSprites[FighterController.currentPlayer2],
                var difference when difference < -70 => criticalSprites[FighterController.currentPlayer2],
                _                                    => neutralSprites[FighterController.currentPlayer2]
            };

            if(currentPlayer1HP <= 0)
            {
                player1Portrait.sprite = skull;
            }

            if(currentPlayer2HP <= 0)
            {
                player2Portrait.sprite = skull;
            }
        }
    }
}
