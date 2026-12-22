using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FallingChessPiece : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string[] animationNames =
    {
        "ChessBPawn", "ChessBKnight", "ChessBBishop", "ChessBRook", "ChessBQueen", "ChessBKing"
    };
    [SerializeField] private float fallSpeed = 25f;
    [SerializeField] private HitStrength strength = HitStrength.Launch;

    private Rigidbody2D rb;
    private Transform owner;

    private float despawnY;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        PickRandomPiece();
    }

    public void Launch(Transform owner, float despawnY)
    {
        this.owner = owner;
        this.despawnY = despawnY;
        rb.linearVelocity = new Vector2(0f, -fallSpeed);
    }

    void Update()
    {
        if (transform.position.y < despawnY)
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

    private void PickRandomPiece()
    {
        List<int> validHashes = new List<int>();
        List<string> missing = new List<string>();

        foreach (string animationName in animationNames)
        {
            int hash = Animator.StringToHash(animationName);
            if (animator.HasState(0, hash)) validHashes.Add(hash);
            else missing.Add(animationName);
        }

        int chosen = validHashes[Random.Range(0, validHashes.Count)];
        animator.Play(chosen, 0, 0f);
    }
}
