using System.Collections;
using UnityEngine;

public class Arrow : MonoBehaviour
{
    [SerializeField] private float speed = 10;

    [SerializeField] private HitStrength strength = HitStrength.Medium;

    private Rigidbody2D rb;
    private Transform owner;
    
    private bool facingLeft = true;
    [SerializeField] private float borderY;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Transform owner, bool facingLeft)
    {
        this.owner = owner;
        this.facingLeft = facingLeft;
        StartCoroutine(WaitThenLaunch());
    }

    IEnumerator WaitThenLaunch()
    {
        yield return new WaitForSeconds(0.35f);
        rb.gravityScale = 2;
        rb.linearVelocity = new Vector2(speed * (facingLeft ? 1 : -1), 0);
    }

    void Update()
    {
        transform.localScale = new Vector3(facingLeft ? 1f : -1f, 1f, 1);
        if (transform.position.y < borderY)
            Destroy(gameObject);
    }

    //copied directly from the big claude
    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;
        if (other.isTrigger) return;                                    // only bodies, not hitboxes
        if (owner != null && other.transform.IsChildOf(owner)) return;  // not the one who dropped it

        IHittable target = other.GetComponentInParent<IHittable>();
        if (target == null) return;                                     // the floor, walls...

        hasHit = true; // one hit only, but the piece keeps falling

        int pushDirection = (owner != null && other.transform.position.x < owner.position.x) ? -1 : 1;
        target.ReceiveHit(new HitInfo(strength, pushDirection));

        Destroy(gameObject);
    }
}
