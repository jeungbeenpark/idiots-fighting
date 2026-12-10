using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonLoadScene : MonoBehaviour, IPointerClickHandler
{
    public string sceneToLoad = "Menu";

    public void OnPointerClick(PointerEventData eventData)
    {
        StartCoroutine(SceneTransition.SceneTransitionCoroutine(sceneToLoad));
    }
}
