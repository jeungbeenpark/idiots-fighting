using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SocialPlatforms;

public class JeungMovement : MonoBehaviour
{
    // all states -> is always in one of these
    private enum State
    {
        Idle,
        Walk,
        Crouch,
        Jump,
        Dash,
        Block,
        Hurt,
        Grappled,
        Down,
        Attack,
        Extra
    }

    private enum Attacks
    {
        None,
        Light, Heavy,
        CrouchLight, CrouchHeavy,
        JumpLight, JumpHeavy,
        DashLight, DashHeavy,
        Ranged,
        Special, Ultimate
    }

    private enum Extra
    {
        None,
        Taunt,
        Win,
        Enter
    }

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

    [Header("Debug")]
    [Tooltip("Just for watching in Play Mode. Don't change it by hand.")]
    [SerializeField] private State currentState = State.Idle;

    // Facing
    private bool isFacingRight = true;

    // Input state (written in Update, consumed in FixedUpdate)
    private float moveInput;        // -1, 0 or 1
    private float jumpBufferTimer;
    private bool jumpCutQueued;
    private bool crouchHeld;
    private int dashRequestDirection; // -1 = left, 1 = right, 0 = nobody asked for a dash

    private bool blockHeld;

    private bool lightPressed;
    private bool heavyPressed;
    private bool specialPressed;
    private bool ultimatePressed;

    // Dash state
    private float dashTimer;
    private float dashVelocityX;
    private float dashCooldownTimer;
    private Key lastTapKey = Key.None;
    private float lastTapTime = float.NegativeInfinity;

    // Crouch state
    private float standingScaleY;

    // Opponent collision (we never push the opponent, and they never push us)
    [SerializeField]private Collider2D myCollider;
    private Collider2D opponentCollider;
    private Rigidbody2D opponentRb;
    private const float OpponentSkin = 0.02f; // small gap kept between the fighters

    [SerializeField]private Animator animator;

    void Awake()
    {
        // get Rigidbody2D
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;

        if (groundCheck == null)
            Debug.LogError($"{name}: groundCheck is not assigned, jumping will not work.", this);

        // used for crouch
        standingScaleY = transform.localScale.y;

        // get opponent's collider and rigidbody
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
        Debug.Log(currentState);
        ReadHorizontalInput();
        ReadJumpInput();
        ReadCrouchInput();
        ReadDashInput();
        ReadBlockInput();
        ReadAttackInput();

        //animator.SetBool("isAble", true);

        animator.SetBool("isWalking", currentState == State.Walk);
        animator.SetBool("isDashing", currentState == State.Dash);
        animator.SetBool("isJumping", currentState == State.Jump);
        animator.SetBool("isCrouching", currentState == State.Crouch);
        animator.SetBool("isBlocking", currentState == State.Block);
        animator.SetFloat("xVelocity", rb.linearVelocity.x * (isFacingRight ? 1 : -1));
        animator.SetFloat("yVelocity", rb.linearVelocity.y);
    }

    // physics goes here
    void FixedUpdate()
    {
        bool grounded = IsOnGround();
        UpdateFacing(grounded);

        // Only touch the axes we want to control, never overwrite the whole vector.
        Vector2 velocity = rb.linearVelocity;
        bool onGround = grounded && velocity.y <= 0.1f;

        // start dash cooldown
        if (currentState != State.Dash)
            dashCooldownTimer -= Time.fixedDeltaTime;

        // STEP 1: should we switch to a different state?
        UpdateState(ref velocity, onGround);

        // STEP 2: do what the (possibly new) state does
        ApplyState(ref velocity);

        // Stop at the opponent instead of pushing them (applies to walking and dashing)
        BlockMovementIntoOpponent(ref velocity);

        rb.linearVelocity = velocity;

        // These are one-time requests, so they are cleared after every physics step
        jumpCutQueued = false;
        dashRequestDirection = 0;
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

    private void ReadBlockInput()
    {
        blockHeld = IsKeyDown(Key.Q);
    }

    private void ReadDashInput()
    {
        if (IsKeyPressed(Key.A)) RegisterTap(Key.A, -1);
        if (IsKeyPressed(Key.D)) RegisterTap(Key.D, 1);
    }

    private void ReadAttackInput()
    {
        lightPressed = IsKeyPressed(Key.E);
        heavyPressed = IsKeyPressed(Key.R);
        specialPressed = IsKeyPressed(Key.F);

        ultimatePressed = IsKeyPressed(Key.X);
    }

    private void RegisterTap(Key key, int direction)
    {
        bool isDoubleTap = key == lastTapKey && Time.time - lastTapTime <= doubleTapWindow;

        if (isDoubleTap)
        {
            // We only ASK for a dash here. The state machine decides if a dash is allowed right now.
            dashRequestDirection = direction;
            lastTapKey = Key.None; // a third tap must not instantly start another dash
        }
        else
        {
            lastTapKey = key;
            lastTapTime = Time.time;
        }
    }

    // --------------------------------------------------------- State machine

    // Switches to a new state and runs the "leaving" and "entering" code.
    private void ChangeState(State newState)
    {
        if (newState == currentState) return;

        ExitState(currentState);
        currentState = newState;
        EnterState(newState);
    }

    // Runs ONCE when we enter a state. Later, this is where animations get started.
    private void EnterState(State state)
    {
        switch (state)
        {
            case State.Crouch:
                //SetCrouchHeight(true);
                break;
        }

        // Later, once we have animations:
        // animator.Play(state.ToString());
    }

    // Runs ONCE when we leave a state. Used to undo things Enter did.
    private void ExitState(State state)
    {
        switch (state)
        {
            case State.Crouch:
                //SetCrouchHeight(false);
                break;
        }
    }

    private Attacks pickAttack(int strength)
    {
        if(currentState == State.Dash || dashCooldownTimer > 0)
        {
            switch (strength)
                {
                    case 0: return Attacks.DashLight;
                    case 1: return Attacks.DashHeavy;
                    case 2: return Attacks.DashHeavy;
                    case 3: return Attacks.Ultimate;
                    default:
                    return Attacks.None;
                }
        }

        switch (currentState)
        {
            case State.Idle:
                switch (strength)
                {
                    case 0: return Attacks.Light;
                    case 1: return Attacks.Heavy;
                    case 2: return Attacks.Special;
                    case 3: return Attacks.Ultimate;
                    default:
                    return Attacks.None;
                }
            case State.Walk:
                switch (strength)
                {
                    case 0: return Attacks.Light;
                    case 1: return Attacks.Heavy;
                    case 2: return Attacks.Special;
                    case 3: return Attacks.Ultimate;
                    default:
                    return Attacks.None;
                }
            case State.Crouch:
                switch (strength)
                {
                    case 0: return Attacks.CrouchLight;
                    case 1: return Attacks.CrouchHeavy;
                    case 2: return Attacks.Special;
                    case 3: return Attacks.Ultimate;
                    default:
                    return Attacks.None;
                }
            case State.Jump:
                switch (strength)
                {
                    case 0: return Attacks.JumpLight;
                    case 1: return Attacks.JumpHeavy;
                    case 2: return Attacks.Special;
                    case 3: return Attacks.Ultimate;
                    default:
                    return Attacks.None;
                }
            default:
                return Attacks.None;

        }
    }

    // STEP 1: decides if we should leave the current state.
    private void UpdateState(ref Vector2 velocity, bool onGround)
    {
        switch (currentState)
        {
            case State.Idle:
            case State.Walk:
            case State.Crouch:
            case State.Block:
            case State.Jump:
                ChooseNextState(ref velocity, onGround);
                break;

            case State.Dash:
                // A dash can't be interrupted. We only leave it when its timer runs out.
                dashTimer -= Time.fixedDeltaTime;
                if (dashTimer <= 0f)
                {
                    dashCooldownTimer = dashCooldown;
                    ChooseNextState(ref velocity, onGround);
                }
                break;
        }
    }

    // The "rulebook" for leaving any non-dash state. The order is the priority:
    // the first rule that matches wins.
    private void ChooseNextState(ref Vector2 velocity, bool onGround)
    {
        // 1. Dash (on the ground, or in the air if allowed) + no blocking
        if (dashRequestDirection != 0 && dashCooldownTimer <= 0f && (onGround || canAirDash) && !(currentState == State.Block) && !(currentState == State.Crouch))
        {
            StartDash(dashRequestDirection);
            return;
        }

        // 2. In the air (what if is knocked down and is falling?)
        if (!onGround)
        {
            ChangeState(State.Jump);
            return;
        }

        // 3. Crouch (this comes BEFORE jump, so you can't jump while crouching)
        if (crouchHeld)
        {
            ChangeState(State.Crouch);
            return;
        }

        if (blockHeld)
        {
            ChangeState(State.Block);
            return;
        }

        // 4. Vertical: buffered jump / variable jump height
        if (jumpBufferTimer > 0f)
        {
            velocity.y = jumpPower;
            jumpBufferTimer = 0f;
            jumpCutQueued = false; // a jump pressed before landing always gets full height
            ChangeState(State.Jump);
            return;
        }

        // 5. Otherwise we are walking or standing still
        ChangeState(moveInput != 0f ? State.Walk : State.Idle);
    }

    private void StartDash(int direction)
    {
        // Forward = dashing toward the side we are facing (i.e. toward the opponent).
        bool isForward = (direction > 0) == isFacingRight;

        dashVelocityX = direction * (isForward ? forwardDashSpeed : backDashSpeed);
        dashTimer = isForward ? forwardDashDuration : backDashDuration;

        ChangeState(State.Dash);

        // Hook for animations / sound effects:
        // animator.SetTrigger(isForward ? "ForwardDash" : "BackDash");
    }

    // STEP 2: what each state actually DOES to the movement.
    private void ApplyState(ref Vector2 velocity)
    {
        // Horizontal: dash overrides normal walking
        switch (currentState)
        {
            case State.Idle:
                velocity.x = 0f;
                break;

            case State.Walk:
                velocity.x = moveInput * speed;
                break;

            case State.Crouch:
                velocity.x = 0f;      // crouching = no walking
                jumpBufferTimer = 0f; // a jump pressed while crouching is thrown away completely
                break;

            case State.Block:
                velocity.x = 0f;      // crouching = no walking
                jumpBufferTimer = 0f; // a jump pressed while crouching is thrown away completely
                break;

            case State.Jump:
                velocity.x = moveInput * speed;
                if (jumpCutQueued && velocity.y > 0f)
                    velocity.y *= jumpCutMultiplier;
                break;

            case State.Dash:
                velocity.x = dashVelocityX;
                break;
        }
    }

    // --------------------------------------------------------------- Crouch

    private void SetCrouchHeight(bool crouch)
    {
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
        if (!grounded || currentState == State.Dash) return;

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