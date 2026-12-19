using UnityEngine;

// Makes a fighter glow white for a moment. You don't have to add this yourself:
// the fighter scripts add it automatically. It needs SpriteWhiteFlash.shader somewhere in your Assets.
public class HitFlash : MonoBehaviour
{
    [Tooltip("How long the white glow lasts, in seconds")]
    [SerializeField] private float flashTime = 0.12f;
    [Tooltip("Optional. If empty, a material is created from the SpriteWhiteFlash shader automatically.")]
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

        if (flashMaterial == null)
        {
            Shader shader = Shader.Find("Custom/SpriteWhiteFlash");
            if (shader != null)
                flashMaterial = new Material(shader);
            else
                Debug.LogWarning($"{name}: shader 'Custom/SpriteWhiteFlash' not found. Put SpriteWhiteFlash.shader into your Assets folder.", this);
        }
    }

    public void Flash()
    {
        if (flashMaterial == null) return;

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
