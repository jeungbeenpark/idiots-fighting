using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    private static Animator anim;

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    public static IEnumerator SceneTransitionCoroutine(string sceneToLoad = "Menu")
    {
        anim.Play("TransitionExit", -1, 0);
        yield return new WaitForSeconds(0.7f);

        anim.Play("TransitionEnter", 0, 0);
        
        SceneManager.LoadSceneAsync(sceneToLoad);
    }

    public static IEnumerator SceneTransitionCoroutine(int sceneToLoad = 1)
    {
        anim.Play("TransitionExit", -1, 0);
        yield return new WaitForSeconds(0.7f);

        anim.Play("TransitionEnter", 0, 0);

        SceneManager.LoadSceneAsync(sceneToLoad);
    }
}
