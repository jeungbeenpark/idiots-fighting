using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ButtonRegister : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public void OnPointerClick(PointerEventData eventData)
    {
        StartCoroutine(CameraController.Shake(0.06f, 0.2f));
        ButtonController.ButtonClick(gameObject.name);
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        ButtonController.activeButton = transform;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ButtonController.activeButton = null;
    }
}
