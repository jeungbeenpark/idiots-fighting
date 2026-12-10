using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public static IEnumerator Shake(float duration, float magnitude)
    {
        Transform targetTransform = Camera.main.transform;

        Vector3 posSaved = targetTransform.position;
        Quaternion rotSaved = targetTransform.rotation;

        float elapsed = 0f;

        while (elapsed < duration)
        {

            targetTransform.position += new Vector3(Random.Range(-0.1f, 0.1f), Random.Range(-0.1f, 0.1f), 0) * magnitude;
            targetTransform.eulerAngles += new Vector3(0, 0, Random.Range(-1f, 1f)) * magnitude;

            elapsed += Time.deltaTime;

            yield return 0;
        }

        targetTransform.position = posSaved;
    }
}
