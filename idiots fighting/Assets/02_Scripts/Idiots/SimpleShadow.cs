using UnityEngine;

public class SimpleShadow : MonoBehaviour
{
    [SerializeField] private string targetTag;
    [SerializeField] private Vector3 offset = new Vector3(0, -3.5f, 0);

    void Update()
    {
        if(GameObject.FindGameObjectWithTag(targetTag) != null)
        {
            Transform target = GameObject.FindGameObjectWithTag(targetTag).transform;

            transform.position = new Vector3(target.position.x, 0, transform.position.z) + offset;
            transform.localScale = new Vector3(Mathf.Clamp(0.3f - target.position.y * 0.15f, 0, 1.5f) * 3.5f, Mathf.Max(0.3f - target.position.y * 0.15f, 0), 1);
        }
        else
        {
            transform.position = new Vector3(0, -700, 0);
            transform.localScale = new Vector3(1, 1, 1);
        }
    }
}
