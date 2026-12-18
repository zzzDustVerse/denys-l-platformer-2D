using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class Movement : MonoBehaviour
{
    [Header("Health")]
    public int hp = 100;
    public GameObject gb;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float acceleration = 35f;
    public float deceleration = 55f;

    [Range(0.1f, 1f)]
    public float airControlMultiplier = 0.8f;

    public float directionChangeMultiplier = 1.5f;

    [Header("Animation")]
    public Animator animator;

    [Header("Jump")]
    public float jumpForce = 10f;
    public float jumpHoldForce = 25f;
    public float maxJumpHoldTime = 0.3f;
    public float fallMultiplier = 2.5f;
    public float jumpCutMultiplier = 0.5f;
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.12f;

    [Header("Wall Jump")]
    public float wallJumpForce = 14f;
    public float wallJumpHorizontalForce = 12f;
    public float wallCheckDistance = 0.15f;
    public float wallJumpCooldown = 0.25f;

    [Header("Wall Slide")]
    public float wallSlideSpeed = 3f;
    public float wallSlideAwaySpeed = 0.65f;
    public float wallSlideAwayAcceleration = 18f;

    [Header("Dash")]
    public float dashSpeed = 20f;
    public float dashTime = 0.15f;
    public float dashCooldown = 0.6f;

    [Header("Dash Echo Effect")]
    public bool enableDashEcho = true;
    public float echoSpawnInterval = 0.035f;
    public float echoLifetime = 0.3f;

    [Range(0f, 1f)]
    public float echoAlpha = 0.5f;

    public Color echoColor = new Color(0.2f, 0.8f, 1f, 1f);
    public int echoSortingOrderOffset = -1;

    [Header("Ground")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.1f;

    [Header("Sounds")]
    public AudioSource DashSound;

    // Components
    private Rigidbody2D rb;
    private CapsuleCollider2D playerCollider;
    private Transform spriteTransform;
    private SpriteRenderer playerSprite;

    // Input
    private Vector2 movementInput;
    private bool jumpHeld;
    private bool jumpPressed;
    private bool dashPressed;

    // States
    private bool isGrounded;
    private bool isDashing;
    private bool canDash = true;
    private bool isJumping;
    private bool isWallJumping;
    private bool touchingLeftWall;
    private bool touchingRightWall;
    private bool isWallSliding;
    private bool facingRight = true;
    private bool isDead;

    // Timers
    private float jumpHoldTimer;
    private float jumpBufferCounter;
    private float coyoteCounter;
    private float wallJumpTimer;
    private float wallJumpDirection;

    // Sprite
    private Vector3 originalSpriteScale;

    // Coroutines
    private Coroutine dashRoutine;
    private Coroutine echoRoutine;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<CapsuleCollider2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            spriteTransform = animator.transform;
            originalSpriteScale = spriteTransform.localScale;
        }
        else
        {
            Debug.LogError("Movement: Animator not found!", this);
        }

        playerSprite = GetComponentInChildren<SpriteRenderer>();

        if (playerSprite == null)
            Debug.LogWarning("Movement: SpriteRenderer not found. Dash echoes disabled.", this);
    }

    private void Update()
    {
        if (isDead)
            return;

        if (hp <= 0)
        {
            Die();
            return;
        }

        ReadInput();
        UpdateAnimation();
        Flip();

        if (jumpPressed)
        {
            jumpBufferCounter = jumpBufferTime;
            jumpPressed = false;
        }

        if (Input.GetButtonUp("Jump"))
        {
            jumpHeld = false;
            CutJump();
        }

        if (Input.GetButtonDown("Jump"))
            jumpHeld = true;

        if (dashPressed)
        {
            dashPressed = false;

            if (canDash && !isDashing)
                dashRoutine = StartCoroutine(Dash());
        }
    }

    private void ReadInput()
    {
        movementInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        movementInput = Vector2.ClampMagnitude(movementInput, 1f);

        if (Input.GetButtonDown("Jump"))
            jumpPressed = true;

        if (Input.GetButton("Jump"))
            jumpHeld = true;

        if (Input.GetKeyDown(KeyCode.LeftShift))
            dashPressed = true;
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float speed = Mathf.Abs(movementInput.x);

        if (isDashing || isWallJumping || isDead)
            speed = 0f;

        animator.SetFloat("Speed", speed);
    }

    private void FixedUpdate()
    {
        if (isDead || rb == null)
            return;

        CheckGround();
        CheckWalls();

        UpdateTimers();

        if (isGrounded)
            isWallJumping = false;

        if (isDashing)
            return;

        HandleJump();

        Move();
        ApplyGravity();
        ApplyWallSlide();
        ApplyJumpHold();
    }

    // ==========================================
    // MOVEMENT
    // ==========================================

    private void Move()
    {
        if (wallJumpTimer > 0f)
            return;

        float targetSpeed = movementInput.x * moveSpeed;

        bool changingDirection =
            Mathf.Abs(movementInput.x) > 0.01f &&
            Mathf.Abs(rb.velocity.x) > 0.1f &&
            Mathf.Sign(movementInput.x) != Mathf.Sign(rb.velocity.x);

        float control = isGrounded ? 1f : airControlMultiplier;

        float rate = Mathf.Abs(movementInput.x) > 0.01f
            ? acceleration * (changingDirection ? directionChangeMultiplier : 1f)
            : deceleration;

        float newVelocityX = Mathf.MoveTowards(
            rb.velocity.x,
            targetSpeed,
            rate * control * Time.fixedDeltaTime
        );

        rb.velocity = new Vector2(
            Mathf.Clamp(newVelocityX, -moveSpeed, moveSpeed),
            rb.velocity.y
        );
    }

    // ==========================================
    // JUMP
    // ==========================================

    private void HandleJump()
    {
        if (jumpBufferCounter <= 0f)
            return;

        // Wall jump takes priority.
        if (!isGrounded && (touchingLeftWall || touchingRightWall))
        {
            WallJump();
            jumpBufferCounter = 0f;
            return;
        }

        if (isGrounded || coyoteCounter > 0f)
        {
            isWallJumping = false;
            Jump();
            jumpBufferCounter = 0f;
        }
    }

    private void Jump()
    {
        rb.velocity = new Vector2(
            rb.velocity.x,
            jumpForce
        );

        isJumping = true;
        jumpHoldTimer = 0f;
        coyoteCounter = 0f;
    }

    private void ApplyJumpHold()
    {
        // Wall jumps cannot be charged.
        if (isWallJumping)
        {
            isJumping = false;
            jumpHoldTimer = 0f;
            return;
        }

        if (!isJumping || !jumpHeld)
            return;

        if (jumpHoldTimer >= maxJumpHoldTime)
            return;

        if (rb.velocity.y <= 0f)
        {
            isJumping = false;
            return;
        }

        rb.velocity += Vector2.up *
            jumpHoldForce * Time.fixedDeltaTime;

        jumpHoldTimer += Time.fixedDeltaTime;
    }

    private void CutJump()
    {
        if (rb == null || !isJumping)
            return;

        if (rb.velocity.y > 0f)
        {
            rb.velocity = new Vector2(
                rb.velocity.x,
                rb.velocity.y * jumpCutMultiplier
            );
        }

        isJumping = false;
    }

    // ==========================================
    // WALL JUMP
    // ==========================================

    private void WallJump()
    {
        wallJumpDirection = touchingLeftWall ? 1f : -1f;

        rb.velocity = new Vector2(
            wallJumpDirection * wallJumpHorizontalForce,
            wallJumpForce
        );

        // Fixed wall jump height.
        isJumping = false;
        jumpHeld = false;
        jumpHoldTimer = 0f;

        isWallJumping = true;

        wallJumpTimer = wallJumpCooldown;
        coyoteCounter = 0f;
        isWallSliding = false;
    }

    // ==========================================
    // TIMERS
    // ==========================================

    private void UpdateTimers()
    {
        if (isGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.fixedDeltaTime;

        jumpBufferCounter -= Time.fixedDeltaTime;
        wallJumpTimer -= Time.fixedDeltaTime;

        jumpBufferCounter = Mathf.Max(0f, jumpBufferCounter);
        coyoteCounter = Mathf.Max(0f, coyoteCounter);
        wallJumpTimer = Mathf.Max(0f, wallJumpTimer);
    }

    // ==========================================
    // GROUND CHECK
    // ==========================================

    private void CheckGround()
    {
        Bounds bounds = playerCollider.bounds;

        float rayLength = groundCheckDistance + 0.02f;
        float sideOffset = bounds.extents.x * 0.65f;

        Vector2 center = new Vector2(
            bounds.center.x,
            bounds.min.y + 0.02f
        );

        Vector2 left = center + Vector2.left * sideOffset;
        Vector2 right = center + Vector2.right * sideOffset;

        bool centerHit = Physics2D.Raycast(
            center, Vector2.down, rayLength, groundLayer
        );

        bool leftHit = Physics2D.Raycast(
            left, Vector2.down, rayLength, groundLayer
        );

        bool rightHit = Physics2D.Raycast(
            right, Vector2.down, rayLength, groundLayer
        );

        isGrounded = centerHit || leftHit || rightHit;
    }

    // ==========================================
    // WALL CHECK
    // ==========================================

    private void CheckWalls()
    {
        Bounds bounds = playerCollider.bounds;

        float[] heights =
        {
            bounds.center.y + bounds.extents.y * 0.6f,
            bounds.center.y,
            bounds.center.y - bounds.extents.y * 0.6f
        };

        touchingLeftWall = false;
        touchingRightWall = false;

        float offset = 0.02f;

        foreach (float y in heights)
        {
            Vector2 leftOrigin = new Vector2(
                bounds.min.x - offset, y
            );

            Vector2 rightOrigin = new Vector2(
                bounds.max.x + offset, y
            );

            RaycastHit2D leftHit = Physics2D.Raycast(
                leftOrigin, Vector2.left, wallCheckDistance, groundLayer
            );

            RaycastHit2D rightHit = Physics2D.Raycast(
                rightOrigin, Vector2.right, wallCheckDistance, groundLayer
            );

            if (leftHit.collider != null)
                touchingLeftWall = true;

            if (rightHit.collider != null)
                touchingRightWall = true;
        }
    }

    // ==========================================
    // GRAVITY
    // ==========================================

    private void ApplyGravity()
    {
        rb.gravityScale = rb.velocity.y < 0f
            ? fallMultiplier
            : 1f;
    }

    // ==========================================
    // WALL SLIDE
    // ==========================================

    private void ApplyWallSlide()
    {
        bool touchingWall = touchingLeftWall || touchingRightWall;

        isWallSliding = !isGrounded &&
                        touchingWall &&
                        rb.velocity.y < 0f &&
                        wallJumpTimer <= 0f &&
                        !isDashing;

        if (!isWallSliding)
            return;

        float slideY = Mathf.Max(rb.velocity.y, -wallSlideSpeed);

        float awayDirection = touchingLeftWall ? 1f : -1f;

        float slideX = Mathf.MoveTowards(
            rb.velocity.x,
            awayDirection * wallSlideAwaySpeed,
            wallSlideAwayAcceleration * Time.fixedDeltaTime
        );

        rb.velocity = new Vector2(slideX, slideY);
    }

    // ==========================================
    // SPRITE FLIP
    // ==========================================

    private void Flip()
    {
        if (spriteTransform == null)
            return;

        if (movementInput.x > 0.01f && !facingRight)
        {
            facingRight = true;

            Vector3 scale = originalSpriteScale;
            scale.x = Mathf.Abs(scale.x);

            spriteTransform.localScale = scale;
        }
        else if (movementInput.x < -0.01f && facingRight)
        {
            facingRight = false;

            Vector3 scale = originalSpriteScale;
            scale.x = -Mathf.Abs(scale.x);

            spriteTransform.localScale = scale;
        }
    }

    // ==========================================
    // DASH
    // ==========================================

    private IEnumerator Dash()
    {
        isDashing = true;
        canDash = false;

        if (DashSound != null)
            DashSound.Play();

        Vector2 dashDirection = movementInput;

        if (dashDirection.sqrMagnitude < 0.01f)
        {
            dashDirection = facingRight
                ? Vector2.right
                : Vector2.left;
        }

        dashDirection.Normalize();

        float oldGravity = rb.gravityScale;

        rb.gravityScale = 0f;
        rb.velocity = dashDirection * dashSpeed;

        if (enableDashEcho && playerSprite != null)
            echoRoutine = StartCoroutine(DashEchoRoutine());

        yield return new WaitForSeconds(dashTime);

        if (rb != null)
        {
            rb.gravityScale = oldGravity;
            rb.velocity *= 0.2f;
        }

        isDashing = false;

        if (echoRoutine != null)
        {
            StopCoroutine(echoRoutine);
            echoRoutine = null;
        }

        yield return new WaitForSeconds(dashCooldown);

        canDash = true;
        dashRoutine = null;
    }

    // ==========================================
    // DASH ECHO
    // ==========================================

    private IEnumerator DashEchoRoutine()
    {
        while (isDashing)
        {
            CreateEcho();
            yield return new WaitForSeconds(echoSpawnInterval);
        }

        echoRoutine = null;
    }

    private void CreateEcho()
    {
        if (playerSprite == null || playerSprite.sprite == null)
            return;

        GameObject echo = new GameObject("Dash Echo");

        echo.transform.position = playerSprite.transform.position;
        echo.transform.rotation = playerSprite.transform.rotation;
        echo.transform.localScale = playerSprite.transform.lossyScale;

        SpriteRenderer echoRenderer =
            echo.AddComponent<SpriteRenderer>();

        echoRenderer.sprite = playerSprite.sprite;
        echoRenderer.flipX = playerSprite.flipX;
        echoRenderer.flipY = playerSprite.flipY;

        echoRenderer.sortingLayerID = playerSprite.sortingLayerID;
        echoRenderer.sortingOrder =
            playerSprite.sortingOrder + echoSortingOrderOffset;

        echoRenderer.sharedMaterial = playerSprite.sharedMaterial;
        echoRenderer.maskInteraction = playerSprite.maskInteraction;

        Color color = echoColor;
        color.a = echoAlpha;

        echoRenderer.color = color;

        StartCoroutine(FadeEcho(echo, echoRenderer));
    }

    private IEnumerator FadeEcho(
        GameObject echo,
        SpriteRenderer echoRenderer)
    {
        float timer = 0f;
        Color color = echoRenderer.color;

        float lifetime = Mathf.Max(0.01f, echoLifetime);

        while (timer < lifetime && echo != null)
        {
            timer += Time.deltaTime;

            color.a = Mathf.Lerp(
                echoAlpha,
                0f,
                Mathf.Clamp01(timer / lifetime)
            );

            echoRenderer.color = color;

            yield return null;
        }

        if (echo != null)
            Destroy(echo);
    }

    // ==========================================
    // HEALTH / DEATH
    // ==========================================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        isDashing = false;
        canDash = false;

        if (dashRoutine != null)
            StopCoroutine(dashRoutine);

        if (echoRoutine != null)
            StopCoroutine(echoRoutine);

        StopAllCoroutines();

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.gravityScale = 1f;
        }

        if (animator != null)
            animator.SetFloat("Speed", 0f);

        if (gb != null)
        {
            Destroy(gb);
            gb = null;
        }
    }

    // ==========================================
    // VALIDATION
    // ==========================================

    private void OnValidate()
    {
        moveSpeed = Mathf.Max(0f, moveSpeed);
        acceleration = Mathf.Max(0f, acceleration);
        deceleration = Mathf.Max(0f, deceleration);

        airControlMultiplier = Mathf.Clamp(
            airControlMultiplier, 0.1f, 1f
        );

        directionChangeMultiplier = Mathf.Max(
            0.1f, directionChangeMultiplier
        );

        wallSlideSpeed = Mathf.Max(0.1f, wallSlideSpeed);
        wallSlideAwaySpeed = Mathf.Max(0f, wallSlideAwaySpeed);
        wallSlideAwayAcceleration = Mathf.Max(0f, wallSlideAwayAcceleration);

        jumpForce = Mathf.Max(0f, jumpForce);
        jumpHoldForce = Mathf.Max(0f, jumpHoldForce);
        maxJumpHoldTime = Mathf.Max(0f, maxJumpHoldTime);

        fallMultiplier = Mathf.Max(0.01f, fallMultiplier);
        jumpCutMultiplier = Mathf.Clamp01(jumpCutMultiplier);

        coyoteTime = Mathf.Max(0f, coyoteTime);
        jumpBufferTime = Mathf.Max(0f, jumpBufferTime);

        wallJumpCooldown = Mathf.Max(0f, wallJumpCooldown);
        wallCheckDistance = Mathf.Max(0f, wallCheckDistance);

        dashSpeed = Mathf.Max(0f, dashSpeed);
        dashTime = Mathf.Max(0.01f, dashTime);
        dashCooldown = Mathf.Max(0f, dashCooldown);

        echoSpawnInterval = Mathf.Max(0.01f, echoSpawnInterval);
        echoLifetime = Mathf.Max(0.01f, echoLifetime);
    }

    // ==========================================
    // DEBUG GIZMOS
    // ==========================================

    private void OnDrawGizmosSelected()
    {
        CapsuleCollider2D col = GetComponent<CapsuleCollider2D>();

        if (col == null)
            return;

        Bounds bounds = col.bounds;

        Gizmos.color = Color.green;

        float sideOffset = bounds.extents.x * 0.65f;

        Vector3 groundCenter = new Vector3(
            bounds.center.x,
            bounds.min.y + 0.02f,
            0f
        );

        Vector3 groundLeft =
            groundCenter + Vector3.left * sideOffset;

        Vector3 groundRight =
            groundCenter + Vector3.right * sideOffset;

        float groundLength = groundCheckDistance + 0.02f;

        Gizmos.DrawLine(
            groundCenter,
            groundCenter + Vector3.down * groundLength
        );

        Gizmos.DrawLine(
            groundLeft,
            groundLeft + Vector3.down * groundLength
        );

        Gizmos.DrawLine(
            groundRight,
            groundRight + Vector3.down * groundLength
        );

        Gizmos.color = Color.blue;

        float offset = 0.02f;

        float[] heights =
        {
            bounds.center.y + bounds.extents.y * 0.6f,
            bounds.center.y,
            bounds.center.y - bounds.extents.y * 0.6f
        };

        foreach (float y in heights)
        {
            Vector3 leftOrigin = new Vector3(
                bounds.min.x - offset,
                y,
                0f
            );

            Vector3 rightOrigin = new Vector3(
                bounds.max.x + offset,
                y,
                0f
            );

            Gizmos.DrawLine(
                leftOrigin,
                leftOrigin + Vector3.left * wallCheckDistance
            );

            Gizmos.DrawLine(
                rightOrigin,
                rightOrigin + Vector3.right * wallCheckDistance
            );
        }
    }
}