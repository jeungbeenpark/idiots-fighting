using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerLukaMovement : MonoBehaviour, IHittable, IWinner, IDefeat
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

    // the four attack buttons (E, R, F, X)
    private enum AttackButton { None, Light, Heavy, Special, Ultimate }

    // which reaction is playing while we are in the Hurt state
    private enum HurtType { Light, Medium, Air, Fling, BlockBreak }

    // Everything we need to know about ONE attack. The numbers live in BuildAttackTable().
    private class AttackData
    {
        public string animationName;  // name of the state in the Animator window (= name of the clip)
        public string hitboxName;     // name of the hitbox GameObject under Luka
        public HitStrength strength;  // how hard it hits (decides the reaction of the opponent)
        public float hitStart;        // when the hitbox switches ON  (0 = start of the animation, 1 = end)
        public float hitEnd;          // when the hitbox switches OFF
        public float forwardSpeed;    // how fast Jeung slides forward during the attack
        public bool inAir;            // true = jump attack: keeps air momentum and ends on landing
        public bool spawnsChessPiece; // true = drops a chess piece on the opponent (Luka's special attack)
        public bool spawnsKnives;

        public AttackData(string animationName, string hitboxName, HitStrength strength,
                          float hitStart, float hitEnd, float forwardSpeed = 0f, bool inAir = false, bool spawnsChessPiece = false, bool spawnsKnives = false)
        {
            this.animationName = animationName;
            this.hitboxName = hitboxName;
            this.strength = strength;
            this.hitStart = hitStart;
            this.hitEnd = hitEnd;
            this.forwardSpeed = forwardSpeed;
            this.inAir = inAir;
            this.spawnsChessPiece = spawnsChessPiece;
            this.spawnsKnives = spawnsKnives;
        }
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

    [Header("Controls")]
    [SerializeField] private Key leftKey = Key.A;
    [SerializeField] private Key rightKey = Key.D;
    [SerializeField] private Key jumpKey = Key.W;
    [SerializeField] private Key crouchKey = Key.S;
    [SerializeField] private Key blockKey = Key.Q;
    [SerializeField] private Key lightKey = Key.E;
    [SerializeField] private Key heavyKey = Key.R;
    [SerializeField] private Key specialKey = Key.F;
    [SerializeField] private Key ultimateKey = Key.X;
    [SerializeField] private Key tauntKey = Key.Z;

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

    [Header("Attack")]
    [Tooltip("How long an attack press is remembered (same idea as the jump buffer)")]
    [SerializeField] private float attackBufferTime = 0.12f;
    [Tooltip("After a FORWARD dash ends, how long you can still press attack to get a dash attack")]
    [SerializeField] private float dashAttackWindow = 0.2f;

    [Header("Getting hit")]
    [SerializeField] private float lightKnockback = 3f;
    [SerializeField] private float mediumKnockback = 5f;
    [SerializeField] private float flingKnockback = 8f;
    [SerializeField] private float flingLaunchSpeed = 12f;
    [Tooltip("Minimum time a fling lasts, so it isn't ended while we still touch the ground")]
    [SerializeField] private float flingMinAirTime = 0.2f;
    [Tooltip("How fast the knockback slows down on the ground")]
    [SerializeField] private float knockbackDecay = 20f;
    [Tooltip("How long Jeung lies on the ground before getting up")]
    [SerializeField] private float downTime = 0.6f;

    [Header("Special attack (chess piece)")]
    [Tooltip("The chess piece prefab (a GameObject with the FallingChessPiece script)")]
    [SerializeField] private FallingChessPiece chessPiecePrefab;
    [Tooltip("The camera the game is actually shown with (Main Camera or Game Camera). Used to find the top and bottom of the screen.")]
    [SerializeField] private Camera viewCamera;
    [Tooltip("How far above the top edge of the screen the piece appears")]
    [SerializeField] private float spawnMarginAboveScreen = 2f;
    [Tooltip("The dead zone starts this far below the bottom edge of the screen. Pieces are removed there.")]
    [SerializeField] private float despawnMarginBelowScreen = 2f;

    [Header("Ranged attack (laser eyes)")]
    [Tooltip("Where the laser starts, relative to PlayerLuka: x = forward, y = eye height. Select PlayerLuka in the Scene view to see a red preview box.")]
    [SerializeField] private Vector2 laserOffset = new Vector2(0.5f, 1.2f);
    [Tooltip("Length of the laser as a fraction of the screen width (0.4 = two fifths)")]
    [Range(0.1f, 1f)]
    [SerializeField] private float laserScreenFraction = 0.4f;
    [Tooltip("Thickness of the bright core of the laser, in world units")]
    [SerializeField] private float laserThickness = 0.15f;
    [SerializeField] private Color laserColor = new Color(1f, 0.1f, 0.1f, 1f);

    [Header("Health and block meter")]
    [SerializeField] private float maxHealth = 130f;
    [SerializeField] private float maxBlockMeter = 100f;
    [Tooltip("Block meter points refilled per second while NOT blocking and NOT attacking")]
    [SerializeField] private float blockRegenPerSecond = 30f;

    [Header("Damage taken (health)")]
    [SerializeField] private float lightDamage = 7f;
    [SerializeField] private float mediumDamage = 12f;
    [SerializeField] private float flingDamage = 15f;
    [SerializeField] private float ultimateDamage = 30f;

    [Header("Block meter cost of a blocked hit")]
    [Tooltip("Ultimates are not listed here: they always drain the whole meter and connect anyway")]
    [SerializeField] private float lightBlockCost = 30f;
    [SerializeField] private float mediumBlockCost = 40f;
    [SerializeField] private float flingBlockCost = 70f;

    [Header("Animation names (must match the state names in the Animator window)")]
    [Tooltip("The standing idle state. After an attack/hit the Animator restarts here and your bool transitions take over.")]
    [SerializeField] private string idleAnimation = "LukaIdle";
    [SerializeField] private string hurtLightAnimation = "LukaHurtLight";
    [SerializeField] private string hurtMediumAnimation = "LukaHurtMedium";
    [SerializeField] private string hurtAirAnimation = "LukaHurtAir";
    [SerializeField] private string flingAnimation = "LukaFling";
    [SerializeField] private string downAnimation = "LukaDown";
    [SerializeField] private string recoverAnimation = "LukaRecover";
    [SerializeField] private string blockBreakAnimation = "LukaHurtBlock";
    [SerializeField] private string winAnimation = "LukaWin";
    [SerializeField] private string tauntAnimation = "LukaTaunt";

    [Header("Facing")]
    [Tooltip("Tick this if your sprite artwork faces right by default.")]
    private bool shouldFaceRight;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Bars")]
    [SerializeField] private Slider blockBar;
    [SerializeField] private Slider blockAfterimage;

    [Header("Prefabs")]
    [SerializeField] private Knives knifePrefab;
    [SerializeField] private GameObject rangedAttack;
    
    [Header("Debug")]
    [Tooltip("Just for watching in Play Mode. Don't change it by hand.")]
    [SerializeField] private State currentState = State.Idle;
    [SerializeField] private float health;
    [SerializeField] private float blockMeter;

    // Facing
    private bool isFacingRight = true;

    // Input state (written in Update, consumed in FixedUpdate)
    private float moveInput;        // -1, 0 or 1
    private float jumpBufferTimer;
    private bool jumpCutQueued;
    private bool crouchHeld;
    private int dashRequestDirection; // -1 = left, 1 = right, 0 = nobody asked for a dash

    private bool blockHeld;
    private bool tauntRequested;   // one-time request, cleared every physics step

    private AttackButton bufferedButton = AttackButton.None;
    private float attackBufferTimer;

    // Dash state
    private float dashTimer;
    private float dashVelocityX;
    private float dashCooldownTimer;
    private bool dashWasForward;
    private float dashAttackTimer;
    private Key lastTapKey = Key.None;
    private float lastTapTime = float.NegativeInfinity;

    // Crouch state
    private float standingScaleY;

    // Attack state
    private Attacks pendingAttack = Attacks.None;
    private Attacks currentAttack = Attacks.None;
    private AttackData currentAttackData;
    private Collider2D currentHitbox;
    private float attackTimer;
    private float attackDuration = 0.5f;
    private bool hitboxIsActive;
    private bool attackHasHit;
    private bool chessPieceSpawned;
    private bool knivesSpawned;
    private Dictionary<Attacks, AttackData> attackTable;
    private Dictionary<Attacks, Collider2D> hitboxes = new Dictionary<Attacks, Collider2D>();
    private List<Collider2D> overlapResults = new List<Collider2D>();
    private ContactFilter2D hitFilter;

    // Hurt state
    private HurtType hurtType;
    private float hurtTimer;
    private float knockbackVelocityX;
    private float pendingLaunchSpeed;
    private float downTimer;
    private bool gettingUp;
    private bool onGroundNow;

    // Fight state
    private bool isWinner;
    private bool isDefeated;        // health reached 0: stays down for good
    private bool winPending;        // the opponent was defeated: play the win animation soon
    private Extra currentExtra = Extra.None;
    private float extraTimer;
    private HitFlash hitFlash;

    // Animation
    private bool animatedByCode; // true while an animation that CODE started is playing (attack, hurt...)
    private Dictionary<string, float> clipLengths = new Dictionary<string, float>();

    // Opponent collision (we never push the opponent, and they never push us)
    [SerializeField]private Collider2D myCollider;
    private Collider2D opponentCollider;
    private Rigidbody2D opponentRb;
    private IHittable opponentHittable;
    private IWinner opponentWinner;
    private IDefeat opponentDefeat;
    private const float OpponentSkin = 0.02f; // small gap kept between the fighters

    [SerializeField]private Animator animator;

    void Start()
    {
        opponent = gameObject.tag == "Player1" ? GameObject.FindGameObjectWithTag("Player2").transform : GameObject.FindGameObjectWithTag("Player1").transform;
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
            opponentCollider = FindBodyCollider(opponent);
            opponentRb = opponent.GetComponent<Rigidbody2D>();
            opponentHittable = opponent.GetComponent<IHittable>();
            opponentWinner = opponent.GetComponent<IWinner>();

            if (opponentCollider == null || myCollider == null)
                Debug.LogWarning($"{name}: both fighters need a Collider2D on the same object as this script's Rigidbody2D, otherwise the no-pushing check is skipped.", this);

            if (opponentHittable == null)
                Debug.LogWarning($"{name}: the opponent has no script that can be hit (add TrainingDummy to it), so attacks will not hurt it.", this);
        }

        // remember how long every animation clip is (used for attack and hurt durations)
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
                clipLengths[clip.name] = clip.length;
        }

        // attacks and their hitboxes
        BuildAttackTable();
        CreateLaserBeam();
        SetUpHitboxes();
        hitFilter = new ContactFilter2D();
        hitFilter.NoFilter();

        // health, block meter and the white glow when hit
        health = maxHealth;
        blockMeter = maxBlockMeter;
        hitFlash = GetComponent<HitFlash>();
        if (hitFlash == null) hitFlash = gameObject.AddComponent<HitFlash>();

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

        GetComponent<HealthInfo>().health = health;
        GetComponent<HealthInfo>().maxHealth = maxHealth;
    }

    IEnumerator afterimageUpdate(float newValue)
    {
        for (int i = 0; i < blockAfterimage.value - newValue; i++)
        {
            yield return new WaitForSeconds(0.1f);
            blockAfterimage.value -= 0.5f;      
        }  
    }
    
    // Update is called once per frame -> only for reading input
    void Update()
    {
        if(!isWinner && !winPending)
        ReadHorizontalInput();
        ReadJumpInput();
        ReadCrouchInput();
        ReadDashInput();
        ReadBlockInput();
        ReadAttackInput();
        ReadTauntInput();

        //animator.SetBool("isAble", true);

        animator.SetBool("isWalking", currentState == State.Walk);
        animator.SetBool("isDashing", currentState == State.Dash);
        animator.SetBool("isJumping", currentState == State.Jump);
        animator.SetBool("isCrouching", currentState == State.Crouch);
        animator.SetBool("isBlocking", currentState == State.Block);
        animator.SetFloat("xVelocity", rb.linearVelocity.x * (isFacingRight ? 1 : -1));
        animator.SetFloat("yVelocity", rb.linearVelocity.y);

        blockBar.value = blockMeter;
        float delta = 1f - Mathf.Exp(-3 * Time.deltaTime);
        blockAfterimage.value = Mathf.Lerp(blockAfterimage.value, blockBar.value, delta);

        GetComponent<HealthInfo>().health = health;
    }

    // physics goes here
    void FixedUpdate()
    {
        bool grounded = IsOnGround();
        UpdateFacing(grounded);

        // Only touch the axes we want to control, never overwrite the whole vector.
        Vector2 velocity = rb.linearVelocity;
        bool onGround = grounded && velocity.y <= 0.1f;
        onGroundNow = onGround;

        // start dash cooldown
        if (currentState != State.Dash)
        {
            dashCooldownTimer -= Time.fixedDeltaTime;
            dashAttackTimer -= Time.fixedDeltaTime;
        }

        // The block meter refills while we are neither blocking nor attacking
        if (currentState != State.Block && currentState != State.Attack)
            blockMeter = Mathf.Min(maxBlockMeter, blockMeter + blockRegenPerSecond * Time.fixedDeltaTime);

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
        tauntRequested = false;
    }

    // ---------------------------------------------------------------- Input

    private void ReadHorizontalInput()
    {
        bool left = IsKeyDown(leftKey);
        bool right = IsKeyDown(rightKey);

        if (left && !right) moveInput = -1f;
        else if (right && !left) moveInput = 1f;
        else moveInput = 0f;
    }

    private void ReadJumpInput()
    {
        // Count the buffer down, then refresh it if W was just pressed.
        jumpBufferTimer -= Time.deltaTime;

        if (IsKeyPressed(jumpKey))
            jumpBufferTimer = jumpBufferTime;

        if (IsKeyReleased(jumpKey))
            jumpCutQueued = true;
    }

    private void ReadCrouchInput()
    {
        crouchHeld = IsKeyDown(crouchKey);
    }

    private void ReadBlockInput()
    {
        blockHeld = IsKeyDown(blockKey);
    }

    private void ReadTauntInput()
    {
        if (IsKeyPressed(tauntKey)) tauntRequested = true;
    }

    private void ReadDashInput()
    {
        if (IsKeyPressed(leftKey)) RegisterTap(leftKey, -1);
        if (IsKeyPressed(rightKey)) RegisterTap(rightKey, 1);
    }

    private void ReadAttackInput()
    {
        // A press is remembered for a short moment (like the jump buffer). Without this a press
        // would be lost whenever no physics step happens in the exact frame you press the key.
        attackBufferTimer -= Time.deltaTime;

        if (IsKeyPressed(lightKey)) BufferAttack(AttackButton.Light);
        if (IsKeyPressed(heavyKey)) BufferAttack(AttackButton.Heavy);
        if (IsKeyPressed(specialKey)) BufferAttack(AttackButton.Special);
        if (IsKeyPressed(ultimateKey)) BufferAttack(AttackButton.Ultimate);
    }

    private void BufferAttack(AttackButton button)
    {
        bufferedButton = button;
        attackBufferTimer = attackBufferTime;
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
    // restart = true: enter the state again even if we are already in it (attack after attack, hit after hit).
    private void ChangeState(State newState, bool restart = false)
    {
        if (newState == currentState && !restart) return;

        ExitState(currentState);
        currentState = newState;
        EnterState(newState);
    }

    // Runs ONCE when we enter a state. Later, this is where animations get started.
    private void EnterState(State state)
    {
        // Coming back from an animation that CODE started (attack, getting hit...)?
        // Then hand control back to the Animator panel: restart at Idle and your bool transitions take over.
        bool isMovementState = state == State.Idle || state == State.Walk || state == State.Crouch
                            || state == State.Jump || state == State.Dash || state == State.Block;
        if (animatedByCode && isMovementState)
        {
            animatedByCode = false;
            PlayAnimation(idleAnimation);
        }

        switch (state)
        {
            case State.Crouch:
                //SetCrouchHeight(true);
                break;

            case State.Attack:
                BeginAttack(pendingAttack);
                break;

            case State.Hurt:
                BeginHurt();
                break;

            case State.Down:
                BeginDown();
                break;

            case State.Extra:
                BeginExtra();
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

            case State.Attack:
                SetHitboxActive(false); // never leave a hitbox switched on
                currentAttack = Attacks.None;
                currentAttackData = null;
                currentHitbox = null;
                break;
        }
    }

    // Which attack does this button give us right now? (None = this button does nothing here)
    private Attacks PickAttack(AttackButton button, bool onGround)
    {
        // No attacking out of block, hit-stun, knockdown...
        switch (currentState)
        {
            case State.Idle:
            case State.Walk:
            case State.Crouch:
            case State.Jump:
            case State.Dash:
            case State.Attack: // = the attack is just ending and the next one was already buffered
                break;
            default:
                return Attacks.None;
        }

        // In the air: only jump attacks
        if (!onGround)
        {
            switch (button)
            {
                case AttackButton.Light: return Attacks.JumpLight;
                case AttackButton.Heavy: return Attacks.JumpHeavy;
                default: return Attacks.None;
            }
        }

        // Dash attack: right after a FORWARD dash (or when it ends while the button is already buffered)
        bool afterForwardDash = dashWasForward && (currentState == State.Dash || dashAttackTimer > 0f);
        if (afterForwardDash)
        {
            if (button == AttackButton.Light) return Attacks.DashLight;
            if (button == AttackButton.Heavy) return Attacks.DashHeavy;
        }

        // On the ground while holding S: crouch attacks (F = ranged attack)
        if (crouchHeld)
        {
            switch (button)
            {
                case AttackButton.Light: return Attacks.CrouchLight;
                case AttackButton.Heavy: return Attacks.CrouchHeavy;
                case AttackButton.Special: return Attacks.Ranged;
                case AttackButton.Ultimate: return Attacks.Ultimate;
                default: return Attacks.None;
            }
        }

        // Standing on the ground
        switch (button)
        {
            case AttackButton.Light: return Attacks.Light;
            case AttackButton.Heavy: return Attacks.Heavy;
            case AttackButton.Special: return Attacks.Special;
            case AttackButton.Ultimate: return Attacks.Ultimate;
            default: return Attacks.None;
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
                    if (dashWasForward) dashAttackTimer = dashAttackWindow;
                    ChooseNextState(ref velocity, onGround);
                }
                break;

            case State.Attack:
                UpdateAttack(ref velocity, onGround);
                break;

            case State.Hurt:
                hurtTimer -= Time.fixedDeltaTime;
                if (hurtType == HurtType.Fling || isDefeated)
                {
                    // Flying (or defeated): we are done when we land (after a short minimum time)
                    if (hurtTimer <= 0f && onGround)
                        ChangeState(State.Down);
                }
                else if (hurtTimer <= 0f)
                {
                    ChooseNextState(ref velocity, onGround);
                }
                break;

            case State.Extra:
                // e.g. the win animation: nothing else is possible until it is finished
                extraTimer -= Time.fixedDeltaTime;
                if (extraTimer <= 0f)
                {
                    currentExtra = Extra.None;
                    ChooseNextState(ref velocity, onGround);
                }
                break;

            case State.Down:
                // A defeated fighter stays down for good
                if (isDefeated) break;

                // first lying on the ground, then getting up
                downTimer -= Time.fixedDeltaTime;
                if (downTimer <= 0f)
                {
                    if (!gettingUp)
                    {
                        gettingUp = true;
                        PlayOneShot(recoverAnimation);
                        downTimer = GetClipLength(recoverAnimation, 0.5f);
                    }
                    else
                    {
                        ChooseNextState(ref velocity, onGround);
                    }
                }
                break;
        }
    }

    // The "rulebook" for leaving any non-dash state. The order is the priority:
    // the first rule that matches wins.
    private void ChooseNextState(ref Vector2 velocity, bool onGround)
    {
        if (isWinner && !winPending)
        {
            return;
        }

        // Won the round? Celebrate first (waits until we are standing on the ground)
        if (winPending && onGround)
        {
            winPending = false;
            currentExtra = Extra.Win;
            ChangeState(State.Extra, true);
            return;
        }

        // Taunt (only while standing or walking on the ground)
        if (tauntRequested && onGround && (currentState == State.Idle || currentState == State.Walk))
        {
            currentExtra = Extra.Taunt;
            ChangeState(State.Extra, true);
            return;
        }

        // Attack: checked before the movement rules, so jump attacks can start in the air and crouch attacks while crouching
        if (attackBufferTimer > 0f)
        {
            Attacks attack = PickAttack(bufferedButton, onGround);
            if (attack != Attacks.None)
            {
                StartAttack(attack);
                return;
            }
        }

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
        dashWasForward = isForward;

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

            case State.Attack:
                // Ground attacks plant Jeung (dash attacks slide forward a bit).
                // Jump attacks keep the momentum we already had.
                if (currentAttackData != null && !currentAttackData.inAir)
                    velocity.x = (isFacingRight ? 1f : -1f) * currentAttackData.forwardSpeed;
                break;

            case State.Hurt:
                // No attacking or jumping out of hit-stun: throw away everything that was pressed.
                jumpBufferTimer = 0f;
                attackBufferTimer = 0f;

                velocity.x = knockbackVelocityX;
                if (onGroundNow) // friction only on the ground, in the air we keep flying
                    knockbackVelocityX = Mathf.MoveTowards(knockbackVelocityX, 0f, knockbackDecay * Time.fixedDeltaTime);

                if (pendingLaunchSpeed > 0f) // fling: one upward kick
                {
                    velocity.y = pendingLaunchSpeed;
                    pendingLaunchSpeed = 0f;
                }
                break;

            case State.Extra:
                velocity.x = 0f;
                jumpBufferTimer = 0f;
                attackBufferTimer = 0f;
                break;

            case State.Down:
                velocity.x = 0f;
                jumpBufferTimer = 0f;
                attackBufferTimer = 0f;
                break;
        }
    }

    // --------------------------------------------------------------- Attack

    // The numbers for every attack. Change them here to tune how the attacks feel.
    //   hitStart / hitEnd = when the hitbox is ON, as a fraction of the animation (0 = start, 1 = end)
    //   forwardSpeed      = how fast Jeung slides forward while attacking
    //   inAir             = jump attack
    private void BuildAttackTable()
    {
        attackTable = new Dictionary<Attacks, AttackData>
        {
            //                         animation (Animator state)  hitbox object name            strength             hitStart hitEnd  fwdSpeed inAir
            { Attacks.Light,       new AttackData("LukaAttackLight",       "LukaAttackLightHB",       HitStrength.Light,  0.25f, 0.50f) },
            { Attacks.Heavy,       new AttackData("LukaAttackHeavy",       "LukaAttackHeavyHB",       HitStrength.Medium, 0.35f, 0.60f) },
            { Attacks.CrouchLight, new AttackData("LukaAttackCrouchLight", "LukaAttackCrouchLightHB", HitStrength.Light,  0.25f, 0.50f) },
            { Attacks.CrouchHeavy, new AttackData("LukaAttackCrouchHeavy", "LukaAttackCrouchHeavyHB", HitStrength.Launch, 0.35f, 0.60f) },
            { Attacks.JumpLight,   new AttackData("LukaAttackJumpLight",   "LukaAttackJumpLightHB",   HitStrength.Light,  0.20f, 0.70f, 0f, true) },
            { Attacks.JumpHeavy,   new AttackData("LukaAttackJumpHeavy",   "LukaAttackJumpHeavyHB",   HitStrength.Medium, 0.30f, 0.75f, 0f, true) },
            { Attacks.DashLight,   new AttackData("LukaAttackDashLight",   "LukaAttackDashLightHB",   HitStrength.Light,  0.20f, 0.50f, 6f) },
            { Attacks.DashHeavy,   new AttackData("LukaAttackDashHeavy",   "LukaAttackDashHeavyHB",   HitStrength.Medium, 0.30f, 0.60f, 5f) },
            // Ranged and Ultimate have no hitbox object yet. They play their animation but can't hit anything.
            // Create a hitbox with exactly the name given here and they start hitting.
            // Special has no melee hitbox (name = null): it drops a chess piece instead, see SpawnChessPiece().
            { Attacks.Ranged,      new AttackData("LukaAttackRangedIdle",  "LukaAttackRangedHB",      HitStrength.Medium, 0.30f, 0.60f) },
            { Attacks.Special,     new AttackData("LukaAttackSpecial",     null,                      HitStrength.Launch, 0.30f, 0.60f, 0f, false, true) },
            { Attacks.Ultimate,    new AttackData("LukaAttackUlt",         null,    HitStrength.Ultimate, 0.40f, 0.70f, 0f, false, false, true) },
        };
    }

    // Finds the hitbox objects by name and switches them all OFF.
    // (A trigger collider that is enabled is active ALL the time, so we only switch it on while attacking.)
    private void SetUpHitboxes()
    {
        Collider2D[] allColliders = GetComponentsInChildren<Collider2D>(true); // true = also inactive ones

        foreach (var pair in attackTable)
        {
            if (string.IsNullOrEmpty(pair.Value.hitboxName)) continue; // this attack has no hitbox on purpose

            Collider2D found = null;
            foreach (Collider2D c in allColliders)
            {
                if (c.gameObject.name == pair.Value.hitboxName)
                {
                    found = c;
                    break;
                }
            }

            if (found == null)
            {
                Debug.Log($"{name}: no hitbox called '{pair.Value.hitboxName}' found, so {pair.Key} will play its animation but can't hit yet.");
                continue;
            }

            if (!found.isTrigger)
                Debug.LogWarning($"{name}: '{found.name}' should have 'Is Trigger' ticked.", found);

            hitboxes[pair.Key] = found;
            found.gameObject.SetActive(false);
        }
    }

    private void StartAttack(Attacks attack)
    {
        pendingAttack = attack;
        attackBufferTimer = 0f;
        bufferedButton = AttackButton.None;
        dashAttackTimer = 0f;

        // restart = true, so it also works when one attack follows directly after another
        ChangeState(State.Attack, true);
    }

    // Runs when we enter the Attack state
    private void BeginAttack(Attacks attack)
    {
        currentAttack = attack;
        currentAttackData = attackTable[attack];
        hitboxes.TryGetValue(attack, out currentHitbox); // stays null if this attack has no hitbox (yet)
        hitboxIsActive = false;
        attackHasHit = false;
        chessPieceSpawned = false;
        knivesSpawned = false;

        attackDuration = Mathf.Max(0.05f, GetClipLength(currentAttackData.animationName, 0.5f));
        attackTimer = attackDuration;

        PlayOneShot(currentAttackData.animationName);
    }

    // Runs every physics step while attacking
    private void UpdateAttack(ref Vector2 velocity, bool onGround)
    {
        attackTimer -= Time.fixedDeltaTime;
        float progress = 1f - attackTimer / attackDuration; // 0 = animation just started, 1 = finished

        // The hitbox is only ON during the "active" part of the animation
        bool shouldBeActive = progress >= currentAttackData.hitStart && progress < currentAttackData.hitEnd;
        SetHitboxActive(shouldBeActive);

        if (currentAttackData.spawnsKnives && !knivesSpawned && progress >= currentAttackData.hitStart)
        {
            knivesSpawned = true;
            SpawnKnives();
        }

        // Special attack: the chess piece is dropped when the "active" part of the animation starts
        if (currentAttackData.spawnsChessPiece && !chessPieceSpawned && progress >= currentAttackData.hitStart)
        {
            chessPieceSpawned = true;
            SpawnChessPiece();
        }

        // One attack can only hit once
        if (hitboxIsActive && !attackHasHit)
            CheckForHit();

        bool animationFinished = attackTimer <= 0f;
        bool landedAfterJumpAttack = currentAttackData.inAir && onGround;
        if (animationFinished || landedAfterJumpAttack)
            ChooseNextState(ref velocity, onGround);
    }

    private void SetHitboxActive(bool active)
    {
        if (currentHitbox == null || hitboxIsActive == active) return;

        currentHitbox.gameObject.SetActive(active);
        hitboxIsActive = active;
    }
    
    private void SpawnKnives()
    {
        for(int i = 0; i < 5; i++)
        {
            Knives spawnedKnife = Instantiate(knifePrefab, new Vector3(transform.position.x + (shouldFaceRight == spriteFacesRight ? -2 : 2) + Random.Range(-1f, 1f), transform.position.y + Random.Range(-2f, 2f), 0), Quaternion.identity);
            spawnedKnife.Launch(transform, shouldFaceRight == spriteFacesRight);
        }
    }

    // Spawns a random chess piece directly above the opponent, above the top edge of the screen.
    // The piece falls by itself (see FallingChessPiece) and removes itself in the dead zone below the screen.
    private void SpawnChessPiece()
    {
        if (opponent == null) return;

        if (chessPiecePrefab == null)
        {
            Debug.LogWarning($"{name}: no chess piece prefab assigned (see 'Special attack' in the Inspector).", this);
            return;
        }

        float x = opponentCollider != null ? opponentCollider.bounds.center.x : opponent.position.x;
        float z = opponent.position.z;

        // Top and bottom edge of what the camera shows
        float spawnY;
        float despawnY;
        Camera cam = viewCamera != null ? viewCamera : Camera.main;
        if (cam != null)
        {
            float depth = Mathf.Abs(cam.transform.position.z - z);
            float topY = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth)).y;
            float bottomY = cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, depth)).y;
            spawnY = topY + spawnMarginAboveScreen;
            despawnY = bottomY - despawnMarginBelowScreen;
        }
        else
        {
            Debug.LogWarning($"{name}: no camera found for the chess piece, using fixed heights. Assign 'View Camera'.", this);
            spawnY = opponent.position.y + 15f;
            despawnY = opponent.position.y - 15f;
        }

        FallingChessPiece piece = Instantiate(chessPiecePrefab, new Vector3(x, spawnY, z), Quaternion.identity);
        piece.Launch(transform, despawnY);
    }

    // Asks the physics engine: is the (active) hitbox touching the opponent right now?
    private void CheckForHit()
    {
        if (opponentHittable == null || currentHitbox == null) return;

        overlapResults.Clear();
        Physics2D.OverlapCollider(currentHitbox, hitFilter, overlapResults);

        foreach (Collider2D other in overlapResults)
        {
            if (other.isTrigger) continue;                       // only bodies, not other hitboxes
            if (!other.transform.IsChildOf(opponent)) continue;  // only the opponent, not the floor or ourselves

            int pushDirection = opponent.position.x >= transform.position.x ? 1 : -1;
            opponentHittable.ReceiveHit(new HitInfo(currentAttackData.strength, pushDirection));

            attackHasHit = true;
            break;
        }
    }

    // ---------------------------------------------------------- Getting hit

    // Called by the attacker (IHittable). Decides how Jeung reacts to the hit.
    public void ReceiveHit(HitInfo hit)
    {
        // Can't be hit when already defeated, while lying on the ground, or while flying through the air
        if (isDefeated) return;
        if (currentState == State.Down) return;
        if (currentState == State.Hurt && hurtType == HurtType.Fling) return;

        // Blocking
        bool guardBroken = false;
        if (currentState == State.Block)
        {
            if (hit.strength == HitStrength.Ultimate)
            {
                // Ultimates drain the whole block meter and connect anyway (the code below handles the hit)
                blockMeter = 0f;
            }
            else
            {
                float cost = BlockCostFor(hit.strength);
                if (blockMeter - cost >= 0f)
                {
                    StartCoroutine(CameraController.Shake(0.1f, 0.2f));
                    // Blocked: no damage and no hit-stun, only the block meter goes down
                    blockMeter -= cost;
                    return;
                }

                // The hit would push the meter below 0: block break
                blockMeter = 0f;
                guardBroken = true;
            }
        }

        bool inAir = !onGroundNow;

        // Which reaction? (Light: Hurt Light / Hurt Air. Medium: Hurt Medium / Fling in the air.
        // Launch and Ultimate: always Fling. A broken guard: Block Break.)
        if (guardBroken)
        {
            hurtType = HurtType.BlockBreak;
        }
        else
        {
            switch (hit.strength)
            {
                case HitStrength.Light:
                    hurtType = inAir ? HurtType.Air : HurtType.Light;
                    break;
                case HitStrength.Medium:
                    hurtType = inAir ? HurtType.Fling : HurtType.Medium;
                    break;
                default:
                    hurtType = HurtType.Fling;
                    break;
            }
        }

        switch (hurtType)
        {
            case HurtType.Light:
                StartCoroutine(CameraController.Shake(0.08f, 0.2f));
                break;
            case HurtType.Air:
                knockbackVelocityX = hit.pushDirection * lightKnockback;
                StartCoroutine(CameraController.Shake(0.17f, 0.2f));
                break;
            case HurtType.Medium:
                StartCoroutine(CameraController.Shake(0.12f, 0.3f));
                break;
            case HurtType.BlockBreak:
                StartCoroutine(CameraController.Shake(0.2f, 0.2f));
                knockbackVelocityX = hit.pushDirection * mediumKnockback;
                break;
            case HurtType.Fling:
                knockbackVelocityX = hit.pushDirection * flingKnockback;
                StartCoroutine(CameraController.Shake(0.2f, 0.3f));
                pendingLaunchSpeed = flingLaunchSpeed;
                break;
        }

        // Health: a broken guard costs no health, every other hit that connects does
        if (!guardBroken)
            health = Mathf.Max(0f, health - DamageFor(hit.strength));

        hitFlash.Flash();
        ChangeState(State.Hurt, true);

        if (health <= 0f)
            Defeat();
    }

    // How much health a hit takes (depends on the strength of the ATTACK)
    private float DamageFor(HitStrength strength)
    {
        switch (strength)
        {
            case HitStrength.Light: return lightDamage;
            case HitStrength.Medium: return mediumDamage;
            case HitStrength.Launch: return flingDamage;
            default: return ultimateDamage;
        }
    }

    // How much block meter a blocked hit takes
    private float BlockCostFor(HitStrength strength)
    {
        switch (strength)
        {
            case HitStrength.Light: return lightBlockCost;
            case HitStrength.Medium: return mediumBlockCost;
            default: return flingBlockCost; // Launch (ultimates never get here)
        }
    }

    // Health reached 0: this fighter stays down for good, and the opponent wins.
    public void Defeat()
    {
        ChangeState(State.Down);
        health = 0;
        isDefeated = true;
        if (opponentWinner != null)
            opponentWinner.Win();
    }

    // Called by the opponent when he is defeated (IWinner). The win animation starts as soon as we are
    // standing on the ground and not in the middle of something that can't be interrupted.
    public void Win()
    {
        if (isDefeated) return;
        isWinner = true;
        winPending = true;
    }

    // Runs when we enter the Hurt state
    private void BeginHurt()
    {
        string animationName;
        switch (hurtType)
        {
            case HurtType.Light: animationName = hurtLightAnimation; break;
            case HurtType.Medium: animationName = hurtMediumAnimation; break;
            case HurtType.Air: animationName = hurtAirAnimation; break;
            case HurtType.BlockBreak: animationName = blockBreakAnimation; break;
            default: animationName = flingAnimation; break;
        }

        PlayOneShot(animationName);

        // A fling lasts until we land. The others last as long as their animation.
        hurtTimer = hurtType == HurtType.Fling ? flingMinAirTime : GetClipLength(animationName, 0.4f);
    }

    // Runs when we enter the Down state
    private void BeginDown()
    {
        PlayOneShot(downAnimation);
        downTimer = downTime;
        gettingUp = false;
    }

    // Runs when we enter the Extra state (win animation, later taunt and so on)
    private void BeginExtra()
    {
        string animationName = null;
        switch (currentExtra)
        {
            case Extra.Win: animationName = winAnimation; break;
            case Extra.Taunt: animationName = tauntAnimation; break;
        }

        if (animationName == null)
        {
            extraTimer = 0f;
            return;
        }

        PlayOneShot(animationName);
        extraTimer = GetClipLength(animationName, 2f);
    }

    // ------------------------------------------------------------ Animation

    // Starts an animation straight from code (used for attacks, getting hit, getting up).
    private void PlayOneShot(string animationName)
    {
        animatedByCode = true;
        PlayAnimation(animationName);
    }

    private void PlayAnimation(string animationName)
    {
        if (animator == null) return;

        int hash = Animator.StringToHash(animationName);
        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"{name}: the Animator has no state called '{animationName}'. Drag that animation clip into the Animator window (or fix the name).", this);
            return;
        }

        animator.Play(hash, 0, 0f); // 0f = always start from the beginning
    }

    private float GetClipLength(string clipName, float fallback)
    {
        return clipLengths.TryGetValue(clipName, out float length) ? length : fallback;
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

        // (also no turning in the middle of an attack or while being hit)
        if (currentState == State.Attack || currentState == State.Hurt || currentState == State.Down) return;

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

    // For a health bar / block bar later
    public float Health => health;
    public float MaxHealth => maxHealth;
    public float BlockMeter => blockMeter;
    public float MaxBlockMeter => maxBlockMeter;
    public bool IsDefeated => isDefeated;

    // Finds the "body" collider of a fighter: the first collider that is switched on and is not a trigger.
    // (A fighter's root object can have a switched-off capsule while the real one sits on a child.)
    private Collider2D FindBodyCollider(Transform root)
    {
        foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>())
        {
            if (c.enabled && !c.isTrigger)
                return c;
        }
        return null;
    }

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

// ------------------------------------------------------------ Laser eyes

// How long the laser is in world units: a fraction of the width of the screen
private float ComputeLaserLength()
{
    Camera cam = viewCamera != null ? viewCamera : Camera.main;
    if (cam == null) return 8f;

    float depth = Mathf.Abs(cam.transform.position.z - transform.position.z);
    float left = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, depth)).x;
    float right = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, depth)).x;
    return Mathf.Abs(right - left) * laserScreenFraction;
}

    // Builds the laser once. It gets exactly the name the attack table looks for, so the normal
    // attack code switches it on/off and checks the hit.
    private void CreateLaserBeam()
    {
        // sizes are in world units, but the beam is a child of PlayerLuka, so convert to local units
        float scaleX = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        float scaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
        float length = ComputeLaserLength() / scaleX;
        float coreThickness = laserThickness / scaleY;
        float glowThickness = coreThickness * 2.5f;
        float dir = spriteFacesRight ? 1f : -1f; // which way "forward" points in local space

        GameObject beam = new GameObject("LukaAttackRangedHB");
        beam.transform.SetParent(transform, false);
        beam.transform.localPosition = new Vector3(laserOffset.x * dir, laserOffset.y, 0f);

        // the area that hits
        BoxCollider2D box = beam.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(length, glowThickness);
        box.offset = new Vector2(dir * length / 2f, 0f);

        // the looks: a soft wide red glow with a brighter thin core on top
        Texture2D texture = Texture2D.whiteTexture;
        Sprite square = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0f, 0.5f), texture.width);
        SpriteRenderer reference = GetComponentInChildren<SpriteRenderer>();

        Color glowColor = new Color(laserColor.r, laserColor.g, laserColor.b, 0.4f);
        Color coreColor = Color.Lerp(laserColor, Color.white, 0.35f);
        AddBeamSprite(beam.transform, square, "Glow", dir * length, glowThickness, glowColor, reference, 1);
        AddBeamSprite(beam.transform, square, "Core", dir * length, coreThickness, coreColor, reference, 2);
    }

    private void AddBeamSprite(Transform parent, Sprite sprite, string objectName, float length, float thickness,
                            Color color, SpriteRenderer reference, int orderOffset)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(length, thickness, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        // draw it in front of Luka (same sorting layer as his sprite)
        if (reference != null)
        {
            sr.sortingLayerID = reference.sortingLayerID;
            sr.sortingOrder = reference.sortingOrder + orderOffset;
        }
        else
        {
            sr.sortingOrder = 10 + orderOffset;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}