using System.Collections;
using UnityEngine;

public class Knives : MonoBehaviour
{
    [SerializeField] private float speed = 25f;

    [SerializeField] private HitStrength strength = HitStrength.Ultimate;

    private Rigidbody2D rb;
    private Collider2D collider;
    private Animator anim;
    private Transform owner;
    
    private bool facingLeft = true;
    [SerializeField] private float borderX;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        collider = GetComponent<Collider2D>();
        collider.enabled = false;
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
        yield return new WaitForSeconds(Random.Range(1.5f, 2f));

        rb.linearVelocity = new Vector2(speed * (facingLeft ? 1 : -1), 0);
        collider.enabled = true;
    }

    void Update()
    {
        transform.localScale = new Vector3(facingLeft ? 0.3f : -0.3f, 0.3f, 1);
        if (!facingLeft && transform.position.x < -borderX || facingLeft && transform.position.x > borderX)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;
        if (other.isTrigger) return;
        if (owner != null && other.transform.IsChildOf(owner)) return;

        IHittable target = other.GetComponentInParent<IHittable>();
        if (target == null) return;

        hasHit = true;

        int pushDirection = (owner != null && other.transform.position.x < owner.position.x) ? -1 : 1;
        target.ReceiveHit(new HitInfo(strength, pushDirection));
    }
}
