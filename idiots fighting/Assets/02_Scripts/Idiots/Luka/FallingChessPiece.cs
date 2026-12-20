using System.Collections.Generic;
using UnityEngine;

// Goes on the chess piece prefab. Luka's special attack spawns it above the opponent and calls Launch().
// The piece then falls straight down (it ignores the ground), hits the opponent once if it touches him,
// and removes itself when it reaches the "dead zone" below the screen.
[RequireComponent(typeof(Rigidbody2D))]
public class FallingChessPiece : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [Tooltip("Names of the animation states in the piece's Animator. One of them is picked at random.")]
    [SerializeField] private string[] animationNames =
    {
        "ChessBPawn", "ChessBKnight", "ChessBBishop", "ChessBRook", "ChessBQueen", "ChessBKing"
    };
    [SerializeField] private float fallSpeed = 25f;
    [Tooltip("How hard the piece hits (Launch = fling)")]
    [SerializeField] private HitStrength strength = HitStrength.Launch;

    private Rigidbody2D rb;
    private Transform owner;     // the fighter who dropped the piece (he can't be hit by it)
    private float despawnY;      // below this height the piece is removed
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // moved by us, not pushed around, never lands on the ground
        rb.gravityScale = 0f;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        // The piece only needs to TOUCH fighters, not push them
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        if (colliders.Length == 0)
            Debug.LogWarning($"{name}: the chess piece has no Collider2D, so it can't hit anyone. Add a Capsule or Box Collider 2D.", this);
        foreach (Collider2D c in colliders)
            c.isTrigger = true;
    }

    void Start()
    {
        PickRandomPiece();
    }

    // Called by the fighter right after spawning the piece
    public void Launch(Transform owner, float despawnY)
    {
        this.owner = owner;
        this.despawnY = despawnY;
        rb.linearVelocity = new Vector2(0f, -fallSpeed);
    }

    void Update()
    {
        // dead zone reached: remove the piece
        if (transform.position.y < despawnY)
            Destroy(gameObject);
    }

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

    // Plays the animation of a random chess piece (only names that really exist in the Animator)
    private void PickRandomPiece()
    {
        if (animator == null)
        {
            Debug.LogWarning($"{name}: no Animator found on the chess piece.", this);
            return;
        }

        List<int> validHashes = new List<int>();
        List<string> missing = new List<string>();

        foreach (string animationName in animationNames)
        {
            int hash = Animator.StringToHash(animationName);
            if (animator.HasState(0, hash)) validHashes.Add(hash);
            else missing.Add(animationName);
        }

        if (missing.Count > 0)
            Debug.LogWarning($"{name}: these chess animations are not states in the Animator and are skipped: {string.Join(", ", missing)}", this);

        if (validHashes.Count == 0) return;

        int chosen = validHashes[Random.Range(0, validHashes.Count)];
        animator.Play(chosen, 0, 0f);
    }
}
