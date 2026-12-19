using UnityEngine;

// Put this on your Dummy object. It does nothing clever: it just lets you SEE that a hit landed
// (flashes red, gets pushed, writes a line in the Console).
public class TrainingDummy : MonoBehaviour, IHittable
{
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private float flashTime = 0.15f;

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
            bool launch = hit.strength == HitStrength.Launch || hit.strength == HitStrength.Ultimate;
            float push = launch ? 8f : (hit.strength == HitStrength.Medium ? 5f : 3f);
            rb.linearVelocity = new Vector2(hit.pushDirection * push, launch ? 8f : 0f);
        }
    }
}