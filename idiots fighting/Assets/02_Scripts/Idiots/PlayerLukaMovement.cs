using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerLukaMovement : MonoBehaviour, IHittable, IWinner, IDefeat
{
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
    private enum AttackButton { None, Light, Heavy, Special, Ultimate }
    private enum HurtType { Light, Medium, Air, Fling, BlockBreak }
    private class AttackData
    {
        public string animationName;  //name of the state in the Animator window (= name of the clip)
        public string hitboxName;     //name of the hitbox GameObject under Luka
        public HitStrength strength;  //how hard it hits (decides the reaction of the opponent)
        public float hitStart;        //when the hitbox switches ON  (0 = start of the animation, 1 = end)
        public float hitEnd;          //when the hitbox switches OFF
        public float forwardSpeed;    //how fast Jeung slides forward during the attack
        public bool inAir;            //true = jump attack: keeps air momentum and ends on landing
        public bool spawnsChessPiece; //true = drops a chess piece on the opponent (Luka's special attack)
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
    [SerializeField] private Transform groundCheck; //used to determine when can jump
    [SerializeField] private LayerMask groundLayer; //used to define ground as the ground
    [SerializeField] private Transform opponent;

    [Header("Movement")]
    public float speed = 5f;
    [SerializeField] private float gravityScale = 4.5f;

    [Header("Controls")]
    
    [SerializeField] private Key leftKey;
    [SerializeField] private Key rightKey;
    [SerializeField] private Key jumpKey;
    [SerializeField] private Key crouchKey;
    [SerializeField] private Key lightKey;
    [SerializeField] private Key heavyKey;  

    [SerializeField] private Key specialKey;   
    [SerializeField] private Key ultimateKey;  
    [SerializeField] private Key blockKey;
    [SerializeField] private Key tauntKey;

    [Header("Jump")]
    public float jumpPower = 10f;
    [SerializeField] private float jumpBufferTime = 0.15f; //used to remember input
    [SerializeField] private float jumpCutMultiplier = 0.5f; //used to cut jumps
    [SerializeField] private float groundCheckRadius = 0.2f;

    [Header("Dash")]
    [SerializeField] private float doubleTapWindow = 0.25f;
    [SerializeField] private float forwardDashSpeed = 14f;
    [SerializeField] private float forwardDashDuration = 0.22f;
    [SerializeField] private float backDashSpeed = 11f;
    [SerializeField] private float backDashDuration = 0.18f;
    [SerializeField] private float dashCooldown = 0.1f;
    [SerializeField] private bool canAirDash = false;

    [Header("Crouch")]
    [SerializeField] private float crouchHeightMultiplier = 0.6f;

    [Header("Attack")]
    [SerializeField] private float attackBufferTime = 0.12f;
    [SerializeField] private float dashAttackWindow = 0.2f;

    [Header("Getting hit")]
    [SerializeField] private float lightKnockback = 3f;
    [SerializeField] private float mediumKnockback = 5f;
    [SerializeField] private float flingKnockback = 8f;
    [SerializeField] private float flingLaunchSpeed = 12f;
    [SerializeField] private float flingMinAirTime = 0.2f;
    [SerializeField] private float knockbackDecay = 20f;
    [SerializeField] private float downTime = 0.6f;

    [Header("Special attack")]
    [SerializeField] private Camera viewCamera;
    [SerializeField] private float spawnMarginAboveScreen = 2f;
    [SerializeField] private float despawnMarginBelowScreen = 2f;

    [Header("Health and block meter")]
    [SerializeField] private float maxHealth = 130f;
    [SerializeField] private float maxBlockMeter = 100f;
    [SerializeField] private float blockRegenPerSecond = 30f;

    [Header("Damage taken")]
    [SerializeField] private float lightDamage = 7f;
    [SerializeField] private float mediumDamage = 12f;
    [SerializeField] private float flingDamage = 15f;
    [SerializeField] private float ultimateDamage = 30f;

    [Header("Block meter cost")]
    [SerializeField] private float lightBlockCost = 30f;
    [SerializeField] private float mediumBlockCost = 40f;
    [SerializeField] private float flingBlockCost = 70f;

    [Header("Animation names")]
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
    private bool shouldFaceRight;
    [SerializeField] private bool spriteFacesRight = true;

    [Header("Bars")]
    [SerializeField] private Slider blockBar;
    [SerializeField] private Slider blockAfterimage;

    [Header("Prefabs")]
    [SerializeField] private Knives knifePrefab;
    [SerializeField] private FallingChessPiece chessPiecePrefab;
    [SerializeField] private GameObject rangedAttack;
    
    [Header("Debug")]
    [SerializeField] private State currentState = State.Idle;
    [SerializeField] private float health;
    [SerializeField] private float blockMeter;

    //Facing
    private bool isFacingRight = true;

    private float moveInput;
    private float jumpBufferTimer;
    private bool jumpCutQueued;
    private bool crouchHeld;
    private int dashRequestDirection;

    private bool blockHeld;
    private bool tauntRequested;

    private AttackButton bufferedButton = AttackButton.None;
    private float attackBufferTimer;

    //Dash state
    private float dashTimer;
    private float dashVelocityX;
    private float dashCooldownTimer;
    private bool dashWasForward;
    private float dashAttackTimer;
    private Key lastTapKey = Key.None;
    private float lastTapTime = float.NegativeInfinity;

    //Attack state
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

    //Hurt state
    private HurtType hurtType;
    private float hurtTimer;
    private float knockbackVelocityX;
    private float pendingLaunchSpeed;
    private float downTimer;
    private bool gettingUp;
    private bool onGroundNow;

    //Fight state
    private bool isWinner;
    private bool isDefeated;        //health reached 0
    private bool winPending;
    private Extra currentExtra = Extra.None;
    private float extraTimer;
    private HitFlash hitFlash;

    //Animation
    private bool animatedByCode;
    private Dictionary<string, float> clipLengths = new Dictionary<string, float>();

    //Opponent collision
    [SerializeField]private Collider2D myCollider;
    private Collider2D opponentCollider;
    private Rigidbody2D opponentRb;
    private IHittable opponentHittable;
    private IWinner opponentWinner;
    private IDefeat opponentDefeat;
    private const float OpponentSkin = 0.02f;

    [SerializeField]private Animator animator;

    void Start()
    {
        leftKey     = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyLeft"));
        rightKey    = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyRight"));
        jumpKey     = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyJump"));
        crouchKey   = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyDuck"));
        lightKey    = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyLight Attack"));
        heavyKey    = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyHeavy Attack"));
        specialKey  = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeySpecial"));
        ultimateKey = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyUltimate"));
        blockKey    = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyBlock"));
        tauntKey    = (Key)System.Enum.Parse(typeof(Key), PlayerPrefs.GetString(gameObject.tag + "KeyTaunt"));

        
        opponent = gameObject.tag == "Player1" ? GameObject.FindGameObjectWithTag("Player2").transform : GameObject.FindGameObjectWithTag("Player1").transform;
        //get Rigidbody2D

        rb.gravityScale = gravityScale;

        //get opponent's collider and rigidbody
        opponentCollider = FindBodyCollider(opponent);
        opponentRb = opponent.GetComponent<Rigidbody2D>();
        opponentHittable = opponent.GetComponent<IHittable>();
        opponentWinner = opponent.GetComponent<IWinner>();

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            clipLengths[clip.name] = clip.length;

        //attacks and their hitboxes
        BuildAttackTable();
        SetUpHitboxes();
        hitFilter = new ContactFilter2D();
        hitFilter.NoFilter();

        //health, block meter and the white glow when hit
        health = maxHealth;
        blockMeter = maxBlockMeter;
        hitFlash = GetComponent<HitFlash>();

        //Start out facing the opponent if there is one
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

    void FixedUpdate()
    {
        bool grounded = IsOnGround();
        UpdateFacing(grounded);

        Vector2 velocity = rb.linearVelocity;
        bool onGround = grounded && velocity.y <= 0.1f;
        onGroundNow = onGround;

        if (currentState != State.Dash)
        {
            dashCooldownTimer -= Time.fixedDeltaTime;
            dashAttackTimer -= Time.fixedDeltaTime;
        }

        if (currentState != State.Block && currentState != State.Attack)
            blockMeter = Mathf.Min(maxBlockMeter, blockMeter + blockRegenPerSecond * Time.fixedDeltaTime);

        UpdateState(ref velocity, onGround);

        ApplyState(ref velocity);

        BlockMovementIntoOpponent(ref velocity);

        rb.linearVelocity = velocity;


        jumpCutQueued = false;
        dashRequestDirection = 0;
        tauntRequested = false;
    }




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

            dashRequestDirection = direction;
            lastTapKey = Key.None; //a third tap must not instantly start another dash
        }
        else
        {
            lastTapKey = key;
            lastTapTime = Time.time;
        }
    }




    private void ChangeState(State newState, bool restart = false)
    {
        if (newState == currentState && !restart) return;

        ExitState(currentState);
        currentState = newState;
        EnterState(newState);
    }

    //this is where animations get started
    private void EnterState(State state)
    {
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

        //animator.Play(state.ToString());
    }

    private void ExitState(State state)
    {
        switch (state)
        {
            case State.Crouch:
                //SetCrouchHeight(false);
                break;

            case State.Attack:
                SetHitboxActive(false);
                currentAttack = Attacks.None;
                currentAttackData = null;
                currentHitbox = null;
                break;
        }
    }

    private Attacks PickAttack(AttackButton button, bool onGround)
    {
        switch (currentState)
        {
            case State.Idle:
            case State.Walk:
            case State.Crouch:
            case State.Jump:
            case State.Dash:
            case State.Attack:
                break;
            default:
                return Attacks.None;
        }

        if (!onGround)
        {
            switch (button)
            {
                case AttackButton.Light: return Attacks.JumpLight;
                case AttackButton.Heavy: return Attacks.JumpHeavy;
                default: return Attacks.None;
            }
        }

        bool afterForwardDash = dashWasForward && (currentState == State.Dash || dashAttackTimer > 0f);
        if (afterForwardDash)
        {
            if (button == AttackButton.Light) return Attacks.DashLight;
            if (button == AttackButton.Heavy) return Attacks.DashHeavy;
        }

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

        switch (button)
        {
            case AttackButton.Light: return Attacks.Light;
            case AttackButton.Heavy: return Attacks.Heavy;
            case AttackButton.Special: return Attacks.Special;
            case AttackButton.Ultimate: return Attacks.Ultimate;
            default: return Attacks.None;
        }
    }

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
                    if (hurtTimer <= 0f && onGround)
                        ChangeState(State.Down);
                }
                else if (hurtTimer <= 0f)
                {
                    ChooseNextState(ref velocity, onGround);
                }
                break;

            case State.Extra:
                extraTimer -= Time.fixedDeltaTime;
                if (extraTimer <= 0f)
                {
                    currentExtra = Extra.None;
                    ChooseNextState(ref velocity, onGround);
                }
                break;

            case State.Down:
                if (isDefeated) break;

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

    private void ChooseNextState(ref Vector2 velocity, bool onGround)
    {
        if (isWinner && !winPending)
        {
            return;
        }

        if (winPending && onGround)
        {
            winPending = false;
            currentExtra = Extra.Win;
            ChangeState(State.Extra, true);
            return;
        }

        if (tauntRequested && onGround && (currentState == State.Idle || currentState == State.Walk))
        {
            currentExtra = Extra.Taunt;
            ChangeState(State.Extra, true);
            return;
        }

        //Attack: checked before the movement rules, so jump attacks can start in the air and crouch attacks while crouching
        if (attackBufferTimer > 0f)
        {
            Attacks attack = PickAttack(bufferedButton, onGround);
            if (attack != Attacks.None)
            {
                StartAttack(attack);
                return;
            }
        }
        if (dashRequestDirection != 0 && dashCooldownTimer <= 0f && (onGround || canAirDash) && !(currentState == State.Block) && !(currentState == State.Crouch))
        {
            StartDash(dashRequestDirection);
            return;
        }
        if (!onGround)
        {
            ChangeState(State.Jump);
            return;
        }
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
        if (jumpBufferTimer > 0f)
        {
            velocity.y = jumpPower;
            jumpBufferTimer = 0f;
            jumpCutQueued = false; //a jump pressed before landing always gets full height
            ChangeState(State.Jump);
            return;
        }
        ChangeState(moveInput != 0f ? State.Walk : State.Idle);
    }

    private void StartDash(int direction)
    {
        bool isForward = (direction > 0) == isFacingRight;
        dashWasForward = isForward;

        dashVelocityX = direction * (isForward ? forwardDashSpeed : backDashSpeed);
        dashTimer = isForward ? forwardDashDuration : backDashDuration;

        ChangeState(State.Dash);
    }
    
    private void ApplyState(ref Vector2 velocity)
    {
        switch (currentState)
        {
            case State.Idle:
                velocity.x = 0f;
                break;

            case State.Walk:
                velocity.x = moveInput * speed;
                break;

            case State.Crouch:
                velocity.x = 0f;      //crouching = no walking
                jumpBufferTimer = 0f; //a jump pressed while crouching is thrown away completely
                break;

            case State.Block:
                velocity.x = 0f;      //crouching = no walking
                jumpBufferTimer = 0f; //a jump pressed while crouching is thrown away completely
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
                if (currentAttackData != null && !currentAttackData.inAir)
                    velocity.x = (isFacingRight ? 1f : -1f) * currentAttackData.forwardSpeed;
                break;

            case State.Hurt:
                jumpBufferTimer = 0f;
                attackBufferTimer = 0f;

                velocity.x = knockbackVelocityX;
                if (onGroundNow) //friction only on the ground, in the air we keep flying
                    knockbackVelocityX = Mathf.MoveTowards(knockbackVelocityX, 0f, knockbackDecay * Time.fixedDeltaTime);

                if (pendingLaunchSpeed > 0f) //fling: one upward kick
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

    private void BuildAttackTable()
    {
        attackTable = new Dictionary<Attacks, AttackData>
        {
            { Attacks.Light,       new AttackData("LukaAttackLight",       "LukaAttackLightHB",         HitStrength.Light,  0.25f, 0.50f) },
            { Attacks.Heavy,       new AttackData("LukaAttackHeavy",       "LukaAttackHeavyHB",         HitStrength.Medium, 0.35f, 0.60f) },
            { Attacks.CrouchLight, new AttackData("LukaAttackCrouchLight", "LukaAttackCrouchLightHB",   HitStrength.Light,  0.25f, 0.50f) },
            { Attacks.CrouchHeavy, new AttackData("LukaAttackCrouchHeavy", "LukaAttackCrouchHeavyHB",   HitStrength.Launch, 0.35f, 0.60f) },
            { Attacks.JumpLight,   new AttackData("LukaAttackJumpLight",   "LukaAttackJumpLightHB",     HitStrength.Light,  0.20f, 0.70f, 0f, true) },
            { Attacks.JumpHeavy,   new AttackData("LukaAttackJumpHeavy",   "LukaAttackJumpHeavyHB",     HitStrength.Medium, 0.30f, 0.75f, 0f, true) },
            { Attacks.DashLight,   new AttackData("LukaAttackDashLight",   "LukaAttackDashLightHB",     HitStrength.Light,  0.20f, 0.50f, 6f) },
            { Attacks.DashHeavy,   new AttackData("LukaAttackDashHeavy",   "LukaAttackDashHeavyHB",     HitStrength.Medium, 0.30f, 0.60f, 5f) },
            { Attacks.Ranged,      new AttackData("LukaAttackRangedIdle",  "LukaAttackRangedHB",        HitStrength.Medium, 0.30f, 0.60f) },
            { Attacks.Special,     new AttackData("LukaAttackSpecial",     null,                        HitStrength.Launch, 0.30f, 0.60f, 0f, false, true) },
            { Attacks.Ultimate,    new AttackData("LukaAttackUlt",         null,                        HitStrength.Ultimate, 0.40f, 0.70f, 0f, false, false, true) },
        };
    }

    private void SetUpHitboxes()
    {
        Collider2D[] allColliders = GetComponentsInChildren<Collider2D>(true); //true = also inactive ones

        foreach (var pair in attackTable)
        {
            if (string.IsNullOrEmpty(pair.Value.hitboxName)) continue; //this attack has no hitbox on purpose

            Collider2D found = null;
            foreach (Collider2D c in allColliders)
            {
                if (c.gameObject.name == pair.Value.hitboxName)
                {
                    found = c;
                    break;
                }
            }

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
        ChangeState(State.Attack, true);
    }

    private void BeginAttack(Attacks attack)
    {
        currentAttack = attack;
        currentAttackData = attackTable[attack];
        hitboxes.TryGetValue(attack, out currentHitbox); //stays null if this attack has no hitbox (yet)
        hitboxIsActive = false;
        attackHasHit = false;
        chessPieceSpawned = false;
        knivesSpawned = false;

        attackDuration = Mathf.Max(0.05f, GetClipLength(currentAttackData.animationName, 0.5f));
        attackTimer = attackDuration;

        PlayOneShot(currentAttackData.animationName);
    }

    private void UpdateAttack(ref Vector2 velocity, bool onGround)
    {
        attackTimer -= Time.fixedDeltaTime;
        float progress = 1f - attackTimer / attackDuration; //0 = animation just started, 1 = finished
        bool shouldBeActive = progress >= currentAttackData.hitStart && progress < currentAttackData.hitEnd;
        SetHitboxActive(shouldBeActive);

        if (currentAttackData.spawnsKnives && !knivesSpawned && progress >= currentAttackData.hitStart)
        {
            knivesSpawned = true;
            SpawnKnives();
        }
        if (currentAttackData.spawnsChessPiece && !chessPieceSpawned && progress >= currentAttackData.hitStart)
        {
            chessPieceSpawned = true;
            SpawnChessPiece();
        }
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
            Knives spawnedKnife = Instantiate(knifePrefab, new Vector3(transform.position.x + (shouldFaceRight == spriteFacesRight ? -2 : 2) + Random.Range(-1f, 1f), transform.position.y + Random.Range(-2f, 1f), 0), Quaternion.identity);
            spawnedKnife.Launch(transform, shouldFaceRight == spriteFacesRight);
        }
    }

    private void SpawnChessPiece()
    {
        float x = opponentCollider != null ? opponentCollider.bounds.center.x : opponent.position.x;
        float z = opponent.position.z;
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
            spawnY = opponent.position.y + 15f;
            despawnY = opponent.position.y - 15f;
        }

        FallingChessPiece piece = Instantiate(chessPiecePrefab, new Vector3(x, spawnY, z), Quaternion.identity);
        piece.Launch(transform, despawnY);
    }

    private void CheckForHit()
    {
        if (opponentHittable == null || currentHitbox == null) return;

        overlapResults.Clear();
        Physics2D.OverlapCollider(currentHitbox, hitFilter, overlapResults);

        foreach (Collider2D other in overlapResults)
        {
            if (other.isTrigger) continue;                       //only bodies, not other hitboxes
            if (!other.transform.IsChildOf(opponent)) continue;  //only the opponent, not the floor or ourselves

            int pushDirection = opponent.position.x >= transform.position.x ? 1 : -1;
            opponentHittable.ReceiveHit(new HitInfo(currentAttackData.strength, pushDirection));

            attackHasHit = true;
            break;
        }
    }

    public void ReceiveHit(HitInfo hit)
    {
        if (isDefeated) return;
        if (currentState == State.Down) return;
        if (currentState == State.Hurt && hurtType == HurtType.Fling) return;
        bool guardBroken = false;
        if (currentState == State.Block)
        {
            if (hit.strength == HitStrength.Ultimate)
            {
                blockMeter = 0f;
            }
            else
            {
                float cost = BlockCostFor(hit.strength);
                if (blockMeter - cost >= 0f)
                {
                    StartCoroutine(CameraController.Shake(0.1f, 0.2f));
                    blockMeter -= cost;
                    return;
                }
                blockMeter = 0f;
                guardBroken = true;
            }
        }

        bool inAir = !onGroundNow;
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
        if (!guardBroken)
            health = Mathf.Max(0f, health - DamageFor(hit.strength));

        hitFlash.Flash();
        ChangeState(State.Hurt, true);

        if (health <= 0f)
            Defeat();
    }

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

    private float BlockCostFor(HitStrength strength)
    {
        switch (strength)
        {
            case HitStrength.Light: return lightBlockCost;
            case HitStrength.Medium: return mediumBlockCost;
            default: return flingBlockCost; //Launch (ultimates never get here)
        }
    }

    public void Defeat()
    {
        ChangeState(State.Down);
        health = 0;
        isDefeated = true;
        if (opponentWinner != null)
            opponentWinner.Win();
    }

    public void Win()
    {
        if (isDefeated) return;
        isWinner = true;
        winPending = true;
    }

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
        hurtTimer = hurtType == HurtType.Fling ? flingMinAirTime : GetClipLength(animationName, 0.4f);
    }

    private void BeginDown()
    {
        PlayOneShot(downAnimation);
        downTimer = downTime;
        gettingUp = false;
    }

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

    private void PlayOneShot(string animationName)
    {
        animatedByCode = true;
        PlayAnimation(animationName);
    }

    private void PlayAnimation(string animationName)
    {
        int hash = Animator.StringToHash(animationName);

        animator.Play(hash, 0, 0f); //0f = always start from the beginning
    }

    private float GetClipLength(string clipName, float fallback)
    {
        return clipLengths.TryGetValue(clipName, out float length) ? length : fallback;
    }

    private void BlockMovementIntoOpponent(ref Vector2 velocity)
    {
        if (myCollider == null || opponentCollider == null || velocity.x == 0f) return;

        Bounds mine = myCollider.bounds;
        Bounds theirs = opponentCollider.bounds;
        float verticalOverlap = Mathf.Min(mine.max.y, theirs.max.y) - Mathf.Max(mine.min.y, theirs.min.y);
        if (verticalOverlap <= OpponentSkin) return;
        float direction = Mathf.Sign(velocity.x);
        if (Mathf.Sign(theirs.center.x - mine.center.x) != direction) return;
        float gap = direction > 0f ? theirs.min.x - mine.max.x : mine.min.x - theirs.max.x;
        float theirApproachSpeed = opponentRb != null ? Mathf.Max(0f, -direction * opponentRb.linearVelocity.x) : 0f;
        float myShare = Mathf.Abs(velocity.x) / (Mathf.Abs(velocity.x) + theirApproachSpeed);

        float maxSpeed = Mathf.Max(gap - OpponentSkin, 0f) * myShare / Time.fixedDeltaTime;
        if (Mathf.Abs(velocity.x) > maxSpeed)
            velocity.x = direction * maxSpeed;
    }

    private void UpdateFacing(bool grounded)
    {
        if (!grounded || currentState == State.Dash) return;
        if (currentState == State.Attack || currentState == State.Hurt || currentState == State.Down) return;

        if (opponent != null)
        {
            float dx = opponent.position.x - transform.position.x;
            if (Mathf.Abs(dx) < 0.01f) return; //standing exactly on top of each other
            shouldFaceRight = dx > 0f;
        }
        else if (moveInput != 0f)
        {
            shouldFaceRight = moveInput > 0f; //no opponent: face where we walk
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
    public float Health => health;
    public float MaxHealth => maxHealth;
    public float BlockMeter => blockMeter;
    public float MaxBlockMeter => maxBlockMeter;
    public bool IsDefeated => isDefeated;

    private Collider2D FindBodyCollider(Transform root)
    {
        foreach (Collider2D other in root.GetComponentsInChildren<Collider2D>())
        {
            if (other.enabled && !other.isTrigger)
                return other;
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


    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}