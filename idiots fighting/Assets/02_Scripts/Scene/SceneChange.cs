using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChange : MonoBehaviour
{
    public int NextScene = 1;

    public void NextSceneButton()
    {
        GameObject.Find("Main Camera").GetComponent<AudioSource>().Play();
        SceneManager.LoadSceneAsync(NextScene);
    }
}
