using UnityEngine;

public class HitFlash : MonoBehaviour
{
    [SerializeField] private float flashTime = 0.12f;
    [SerializeField] private Material flashMaterial;

    private SpriteRenderer[] spriteRenderers;
    private Material[] normalMaterials;
    private float timer;

    void Awake()
    {
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        normalMaterials = new Material[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            normalMaterials[i] = spriteRenderers[i].sharedMaterial;
    }

    public void Flash()
    {
        timer = flashTime;
        foreach (SpriteRenderer sr in spriteRenderers)
            sr.sharedMaterial = flashMaterial;
    }

    void Update()
    {
        if (timer <= 0f) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
                spriteRenderers[i].sharedMaterial = normalMaterials[i];
        }
    }
}
