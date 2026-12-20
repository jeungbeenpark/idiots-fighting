using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraPanWithMouse : MonoBehaviour
{
    private float posDifference, posDifferenceY;

    void Update()
    {
        if((GameObject.FindGameObjectWithTag("Player1") != null && (GameObject.FindGameObjectWithTag("Player1").GetComponent<HealthInfo>().health <= 0 || GameObject.FindGameObjectWithTag("Player2").GetComponent<HealthInfo>().health <= 0)) || SceneManager.GetSceneAt(SceneManager.loadedSceneCount - 1).name != "Stage")
        {
            posDifference = -7 * (Screen.width / 2 - Input.mousePosition.x) / Screen.width;
            posDifferenceY = -7 * (Screen.height / 2 - Input.mousePosition.y) / Screen.height;

            float delta = 1f - Mathf.Exp(-2 * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, new Vector3(-posDifference * 0.2f, posDifferenceY * -0.2f, transform.position.z), delta);
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(new Vector3(-posDifferenceY, posDifference, posDifference * 0.3f)), delta);
        } 
    }
}
