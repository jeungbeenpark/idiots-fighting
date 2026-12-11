using UnityEngine;
using UnityEngine.InputSystem;

public class JeungMovementBasicScript : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Transform groundCheck; // used to determine when Jeung can jump
    [SerializeField] private LayerMask groundLayer; // used to define ground as the ground
    [Tooltip("Used to determine what way Jeung is facing")]
    [SerializeField] private Transform opponent;

    [Header("Movement")]
    public float speed = 5f;
    [SerializeField] private float gravityScale = 4.5f;

    [Header("Jump")]
    public float jumpPower = 10f;
    [Tooltip("How long a jump press is remembered while still in the air")]
    [SerializeField] private float jumpBufferTime = 0.15f; // used to remember input
    [Tooltip("Upward velocity is multiplied by this when W is released early -> short jump")]
    [SerializeField] private float jumpCutMultiplier = 0.5f; // used to cut jumps
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("Dash")]
    [Tooltip("Max time between the two taps of a movement key")]
    [SerializeField] private float doubleTapWindow = 0.25f;
    [SerializeField] private float forwardDashSpeed = 14f;
    [SerializeField] private float forwardDashDuration = 0.22f;
    [SerializeField] private float backDashSpeed = 11f;
    [SerializeField] private float backDashDuration = 0.18f;
    [Tooltip("Pause after a dash ends before another one can start.")]
    [SerializeField] private float dashCooldown = 0.1f;
    [SerializeField] private bool canAirDash = false;

    [Header("Crouch")]
    [Tooltip("Height while crouching as a fraction of the standing height (0.6 = 60%)")]
    [Range(0.2f, 1f)]
    [SerializeField] private float crouchHeightMultiplier = 0.6f;

    [Header("Facing")]
    [Tooltip("Tick this if your sprite artwork faces right by default.")]
    [SerializeField] private bool spriteFacesRight = true;

    // Facing
    private bool isFacingRight = true;

    // Input state (written in Update, consumed in FixedUpdate)
    private float moveInput;        // -1, 0 or 1
    private float jumpBufferTimer;
    private bool jumpCutQueued;
    private bool crouchHeld;

    // Dash state
    private bool isDashing;
    private float dashTimer;
    private float dashVelocityX;
    private float dashCooldownTimer;
    private Key lastTapKey = Key.None;
    private float lastTapTime = float.NegativeInfinity;

    // Crouch state
    private bool isCrouching;
    private float standingScaleY;

    // Opponent collision (we never push the opponent, and they never push us)
    private Collider2D myCollider;
    private Collider2D opponentCollider;
    private Rigidbody2D opponentRb;
    private const float OpponentSkin = 0.02f; // small gap kept between the fighters

    void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;

        if (groundCheck == null)
            Debug.LogError($"{name}: groundCheck is not assigned, jumping will not work.", this);

        standingScaleY = transform.localScale.y;
        myCollider = GetComponent<Collider2D>();

        if (opponent != null)
        {
            opponentCollider = opponent.GetComponent<Collider2D>();
            opponentRb = opponent.GetComponent<Rigidbody2D>();

            if (opponentCollider == null || myCollider == null)
                Debug.LogWarning($"{name}: both fighters need a Collider2D on the same object as this script's Rigidbody2D, otherwise the no-pushing check is skipped.", this);
        }

        // Start out facing the opponent if there is one
        bool startFacingRight = isFacingRight;
        if (opponent != null)
        {
            if (opponent.position.x > transform.position.x)
            {
                startFacingRight = true;
            }

            else
            {
                startFacingRight = false;
            }
        }

        SetFacing(startFacingRight);
    }

    // Update is called once per frame -> only for reading input
    void Update()
    {
        ReadHorizontalInput();
        ReadJumpInput();
        ReadCrouchInput();
        ReadDashInput();
    }

    // physics goes here
    void FixedUpdate()
    {
        bool grounded = IsOnGround();
        UpdateFacing(grounded);

        // Only touch the axes we want to control, never overwrite the whole vector.
        Vector2 velocity = rb.linearVelocity;

        // Crouch: only possible while standing on the ground (not while rising from a jump or dashing)
        UpdateCrouch(grounded && velocity.y <= 0.1f);

        // Horizontal: dash overrides normal walking
        if (isDashing)
        {
            velocity.x = dashVelocityX;
            dashTimer -= Time.fixedDeltaTime;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                dashCooldownTimer = dashCooldown;
            }
        }
        else
        {
            // crouching = no walking
            velocity.x = isCrouching ? 0f : moveInput * speed;
            dashCooldownTimer -= Time.fixedDeltaTime;
        }

        // Stop at the opponent instead of pushing them (applies to walking and dashing)
        BlockMovementIntoOpponent(ref velocity);

        // Vertical: buffered jump / variable jump height
        // A jump pressed while crouching is thrown away completely, not saved for later
        if (isCrouching) jumpBufferTimer = 0f;

        bool canJump = grounded && !isDashing && !isCrouching && velocity.y <= 0.1f;
        if (jumpBufferTimer > 0f && canJump)
        {
            velocity.y = jumpPower;
            jumpBufferTimer = 0f;
        }
        else if (jumpCutQueued && velocity.y > 0f)
        {
            velocity.y *= jumpCutMultiplier;
        }
        jumpCutQueued = false;

        rb.linearVelocity = velocity;
    }

    // ---------------------------------------------------------------- Input

    private void ReadHorizontalInput()
    {
        bool left = IsKeyDown(Key.A);
        bool right = IsKeyDown(Key.D);

        if (left && !right) moveInput = -1f;
        else if (right && !left) moveInput = 1f;
        else moveInput = 0f;
    }

    private void ReadJumpInput()
    {
        // Count the buffer down, then refresh it if W was just pressed.
        jumpBufferTimer -= Time.deltaTime;

        if (IsKeyPressed(Key.W))
            jumpBufferTimer = jumpBufferTime;

        if (IsKeyReleased(Key.W))
            jumpCutQueued = true;
    }

    private void ReadCrouchInput()
    {
        crouchHeld = IsKeyDown(Key.S);
    }

    private void ReadDashInput()
    {
        if (IsKeyPressed(Key.A)) RegisterTap(Key.A, -1);
        if (IsKeyPressed(Key.D)) RegisterTap(Key.D, 1);
    }

    private void RegisterTap(Key key, int direction)
    {
        bool isDoubleTap = key == lastTapKey && Time.time - lastTapTime <= doubleTapWindow;

        if (isDoubleTap)
        {
            TryStartDash(direction);
            lastTapKey = Key.None; // a third tap must not instantly start another dash
        }
        else
        {
            lastTapKey = key;
            lastTapTime = Time.time;
        }
    }

    // ----------------------------------------------------------------- Dash

    private void TryStartDash(int direction)
    {
        if (isDashing || isCrouching || dashCooldownTimer > 0f) return;
        if (!canAirDash && !IsOnGround()) return;

        // Forward = dashing toward the side we are facing (i.e. toward the opponent).
        bool isForward = (direction > 0) == isFacingRight;

        dashVelocityX = direction * (isForward ? forwardDashSpeed : backDashSpeed);
        dashTimer = isForward ? forwardDashDuration : backDashDuration;
        isDashing = true;

        // Hook for animations / sound effects:
        // animator.SetTrigger(isForward ? "ForwardDash" : "BackDash");
    }

    // --------------------------------------------------------------- Crouch

    private void UpdateCrouch(bool onGround)
    {
        SetCrouching(crouchHeld && onGround && !isDashing);
    }

    private void SetCrouching(bool crouch)
    {
        if (crouch == isCrouching) return;
        isCrouching = crouch;

        // Placeholder until we have animations: squash the whole object vertically.
        // The collider is squashed with it, so a crouching Jeung is also a smaller target.
        Vector3 scale = transform.localScale;
        float newScaleY = standingScaleY * (crouch ? crouchHeightMultiplier : 1f);
        float ratio = newScaleY / scale.y;

        // Scaling happens around the object's pivot. Without this correction the feet would
        // move up (crouch) or sink into the floor (stand up) whenever the pivot isn't at the feet.
        float pivotY = rb.position.y;
        float feetY = myCollider != null ? myCollider.bounds.min.y : pivotY;
        rb.position = new Vector2(rb.position.x, feetY - (feetY - pivotY) * ratio);

        scale.y = newScaleY;
        transform.localScale = scale;
    }

    // ------------------------------------------------------------- Opponent

    private void BlockMovementIntoOpponent(ref Vector2 velocity)
    {
        if (myCollider == null || opponentCollider == null || velocity.x == 0f) return;

        Bounds mine = myCollider.bounds;
        Bounds theirs = opponentCollider.bounds;

        // Only block when we are at the same height, so jumping over the opponent still works.
        float verticalOverlap = Mathf.Min(mine.max.y, theirs.max.y) - Mathf.Max(mine.min.y, theirs.min.y);
        if (verticalOverlap <= OpponentSkin) return;

        // Only block when we are moving TOWARD them (moving away is always allowed).
        float direction = Mathf.Sign(velocity.x);
        if (Mathf.Sign(theirs.center.x - mine.center.x) != direction) return;

        // Free space between our leading edge and their closest edge.
        float gap = direction > 0f ? theirs.min.x - mine.max.x : mine.min.x - theirs.max.x;

        // If they are walking toward us too, we only get our share of the gap so we don't overlap.
        float theirApproachSpeed = opponentRb != null ? Mathf.Max(0f, -direction * opponentRb.linearVelocity.x) : 0f;
        float myShare = Mathf.Abs(velocity.x) / (Mathf.Abs(velocity.x) + theirApproachSpeed);

        float maxSpeed = Mathf.Max(gap - OpponentSkin, 0f) * myShare / Time.fixedDeltaTime;
        if (Mathf.Abs(velocity.x) > maxSpeed)
            velocity.x = direction * maxSpeed;
    }

    // --------------------------------------------------------------- Facing

    private void UpdateFacing(bool grounded)
    {
        // no turning mid-air
        if (!grounded || isDashing) return;

        bool shouldFaceRight;
        if (opponent != null)
        {
            float dx = opponent.position.x - transform.position.x;
            if (Mathf.Abs(dx) < 0.01f) return; // standing exactly on top of each other
            shouldFaceRight = dx > 0f;
        }
        else if (moveInput != 0f)
        {
            shouldFaceRight = moveInput > 0f; // no opponent: face where we walk
        }
        else
        {
            return;
        }

        if (shouldFaceRight != isFacingRight)
            SetFacing(shouldFaceRight);
    }

    private void SetFacing(bool faceRight)
    {
        isFacingRight = faceRight;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (faceRight == spriteFacesRight ? 1f : -1f);
        transform.localScale = scale;
    }

    // -------------------------------------------------------------- Helpers

    private bool IsOnGround()
    {
        if (groundCheck == null) return false;
        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    private bool IsKeyDown(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].isPressed;
    }

    private bool IsKeyPressed(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }

    private bool IsKeyReleased(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].wasReleasedThisFrame;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}