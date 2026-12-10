using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonController : MonoBehaviour
{
    public static Transform activeButton;
    public static AudioSource audioSource;

    public Transform indicator;

    void Start()
    {
        audioSource = gameObject.GetComponent<AudioSource>();
    }

    void Update()
    {
        if(activeButton != null)
        {
            indicator.gameObject.SetActive(true);
            indicator.position = activeButton.position;
        }
        else
        {
            indicator.gameObject.SetActive(false);
        }
    }

    public static void ButtonClick(string name)
    {
        audioSource.Play();
    }
}
