using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonRegister : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private bool indicator = true;

    public void OnPointerClick(PointerEventData eventData)
    {
        Time.timeScale = 1f;
        StartCoroutine(CameraController.Shake(0.06f, 0.2f));
        ButtonController.ButtonClick(gameObject.name);
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        if(indicator)
        ButtonController.activeButton = transform;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if(indicator)
        ButtonController.activeButton = null;
    }
}
