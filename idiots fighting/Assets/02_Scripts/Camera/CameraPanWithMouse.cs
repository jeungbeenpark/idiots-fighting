using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraPanWithMouse : MonoBehaviour
{
    private float posDifference, posDifferenceY;

    void Update()
    {
        posDifference = -7 * (Screen.width / 2 - Input.mousePosition.x) / Screen.width;
        posDifferenceY = -7 * (Screen.height / 2 - Input.mousePosition.y) / Screen.height;

        transform.position = Vector3.Lerp(transform.position, new Vector3(-posDifference * 0.2f, posDifferenceY * -0.2f, transform.position.z), 4 * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(new Vector3(-posDifferenceY, posDifference, posDifference * 0.3f)), 3 * Time.deltaTime);
    }
}
