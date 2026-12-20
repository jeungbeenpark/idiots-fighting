using System.Collections;
using UnityEngine;

public class Knives : MonoBehaviour
{
    [SerializeField] private float speed = 25f;

    [SerializeField] private HitStrength strength = HitStrength.Ultimate;

    private Rigidbody2D rb;
    private Animator anim;
    private Transform owner;
    
    private bool facingLeft = true;
    [SerializeField] private float borderX;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        anim.speed = Random.Range(0.6f, 1.2f);
    }

    public void Launch(Transform owner, bool facingLeft)
    {
        this.owner = owner;
        this.facingLeft = facingLeft;
        StartCoroutine(WaitThenLaunch());
    }

    IEnumerator WaitThenLaunch()
    {
        yield return new WaitForSeconds(Random.Range(1f, 1.5f));

        rb.linearVelocity = new Vector2(speed * (facingLeft ? 1 : -1), 0);
    }

    void Update()
    {
        transform.localScale = new Vector3(facingLeft ? 0.3f : -0.3f, 0.3f, 1);
        if (!facingLeft && transform.position.x < -borderX || facingLeft && transform.position.x > borderX)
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
    }
}
