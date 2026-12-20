using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraTrackPlayers : MonoBehaviour
{
    private float posDifference, posDifferenceY;
    
    private Transform player1;
    private Transform player2;

    void Start()
    {
        
    }
    void Update()
    {
        if(GameObject.FindGameObjectWithTag("Player1") != null && SceneManager.GetSceneAt(SceneManager.loadedSceneCount - 1).name == "Stage" && !(GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health <= 0 || GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health <= 0)){
            player1 = GameObject.FindGameObjectWithTag("Player1").transform;
            player2 = GameObject.FindGameObjectWithTag("Player2").transform;

            posDifference = (player1.position.x + player2.position.x) / 2;
            posDifferenceY = (player1.position.y + player2.position.y) / 2;

            float delta = 1f - Mathf.Exp(-2 * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, new Vector3(Mathf.Clamp(-posDifference * 0.5f, -0.35f, 0.35f), player1.gameObject.GetComponent<HealthInfo>().health <= 0 || player2.gameObject.GetComponent<HealthInfo>().health <= 0 ? 0 : posDifferenceY * 0.4f, transform.position.z), delta);
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(new Vector3(-posDifferenceY, posDifference, player1.gameObject.GetComponent<HealthInfo>().health <= 0 || player2.gameObject.GetComponent<HealthInfo>().health <= 0 ? 0 : posDifference * 0.2f)), delta);
        }
    }
}
