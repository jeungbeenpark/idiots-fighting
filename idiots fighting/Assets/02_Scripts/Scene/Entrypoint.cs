using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Entrypoint : MonoBehaviour
{
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        StartCoroutine(LoadAsyncScene());   
    }

    IEnumerator LoadAsyncScene()
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("Menu");

        while (!asyncLoad.isDone)
        {
            yield return null;
        }
    }

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.W))
        {
            Debug.Log("Bro");
        }
        Application.targetFrameRate = Mathf.Min(Application.targetFrameRate, 120);
    }
}
