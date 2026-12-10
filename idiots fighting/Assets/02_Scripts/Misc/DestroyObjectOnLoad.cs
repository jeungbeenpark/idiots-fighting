using UnityEngine;

public class DestroyObjectOnLoad : MonoBehaviour
{
    void Start()
    {
        Destroy(gameObject);
    }
}
