using UnityEngine;

// Put this on your Dummy object. It does nothing clever: it just lets you SEE that a hit landed
// (flashes red, gets pushed, writes a line in the Console).
public class TrainingDummy : MonoBehaviour, IHittable
{
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private float flashTime = 0.15f;

    [Header("Getting hit")]
    [SerializeField] private float lightPush = 3f;
    [SerializeField] private float mediumPush = 5f;
    [SerializeField] private float launchPush = 8f;
    [SerializeField] private float launchUp = 8f;

    private Rigidbody2D rb;
    private float flashTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f && sprite != null) sprite.color = Color.white;
        }
    }

    public void ReceiveHit(HitInfo hit)
    {
        Debug.Log($"Dummy was hit: {hit.strength}");

        if (sprite != null) sprite.color = Color.red;
        flashTimer = flashTime;

        if (rb != null)
        {
            float push = hit.strength == HitStrength.Launch ? launchPush
                    : hit.strength == HitStrength.Medium ? mediumPush
                    : lightPush;
            float up = hit.strength == HitStrength.Launch ? launchUp : 0f;
            rb.linearVelocity = new Vector2(hit.pushDirection * push, up);
        }
    }
}
