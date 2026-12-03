using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Movement : MonoBehaviour
{
    public int hp = 100;
    public GameObject gb;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float acceleration = 35f;
    public float deceleration = 45f;

    [Header("Jump")]
    public float jumpForce = 10f;
    public float jumpHoldForce = 25f;
    public float maxJumpHoldTime = 0.3f;
    public float fallMultiplier = 2.5f;
    public float jumpCutMultiplier = 0.5f;

    [Header("Wall Jump")]
    public float wallJumpForce = 14f;
    public float wallJumpHorizontalForce = 12f;
    public float wallCheckDistance = 0.15f;
    public float wallJumpCooldown = 0.25f;

    [Header("Dash")]
    public float dashSpeed = 20f;
    public float dashTime = 0.15f;
    public float dashCooldown = 0.6f;

    [Header("Ground")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.1f;

    private Rigidbody2D rb;
    private Collider2D playerCollider;

    private Vector2 movementInput;

    private bool isGrounded;
    private bool isDashing;
    private bool canDash = true;

    private bool touchingLeftWall;
    private bool touchingRightWall;

    private bool isJumping;
    private bool jumpPressed;

    private float jumpHoldTimer;
    private float wallJumpTimer;
    private float wallJumpDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Update()
    {
        if (hp <= 0)
        {
            if (gb != null)
                Destroy(gb);

            return;
        }

        movementInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        if (movementInput.magnitude > 1f)
            movementInput.Normalize();

        CheckGround();
        CheckWalls();

        if (Input.GetButtonDown("Jump"))
        {
            jumpPressed = true;
        }

        if (Input.GetButtonUp("Jump"))
        {
            isJumping = false;

            if (rb.velocity.y > 0f)
            {
                rb.velocity = new Vector2(
                    rb.velocity.x,
                    rb.velocity.y * jumpCutMultiplier
                );
            }
        }

        if (Input.GetKeyDown(KeyCode.LeftShift) &&
            canDash && !isDashing)
        {
            StartCoroutine(Dash());
        }
    }

    private void FixedUpdate()
    {
        if (hp <= 0 || isDashing)
        {
            jumpPressed = false;
            return;
        }

        if (wallJumpTimer > 0f)
        {
            wallJumpTimer -= Time.fixedDeltaTime;
        }

        if (jumpPressed)
        {
            if (isGrounded)
            {
                Jump();
            }
            else if (touchingLeftWall || touchingRightWall)
            {
                WallJump();
            }

            jumpPressed = false;
        }

        Move();
        ApplyGravity();

        if (isJumping &&
            Input.GetButton("Jump") &&
            jumpHoldTimer < maxJumpHoldTime &&
            rb.velocity.y > 0f)
        {
            rb.velocity += Vector2.up *
                jumpHoldForce * Time.fixedDeltaTime;

            jumpHoldTimer += Time.fixedDeltaTime;
        }
    }

    private void Move()
    {
        if (wallJumpTimer > 0f)
            return;

        float targetSpeed = movementInput.x * moveSpeed;

        float rate = Mathf.Abs(movementInput.x) > 0.01f
            ? acceleration
            : deceleration;

        float newVelocityX = Mathf.MoveTowards(
            rb.velocity.x,
            targetSpeed,
            rate * Time.fixedDeltaTime
        );

        rb.velocity = new Vector2(
            newVelocityX,
            rb.velocity.y
        );
    }

    private void Jump()
    {
        rb.velocity = new Vector2(
            rb.velocity.x,
            jumpForce
        );

        isJumping = true;
        jumpHoldTimer = 0f;
    }

    private void WallJump()
    {
        if (touchingLeftWall)
            wallJumpDirection = 1f;
        else
            wallJumpDirection = -1f;

        rb.velocity = new Vector2(
            wallJumpDirection * wallJumpHorizontalForce,
            wallJumpForce
        );

        isJumping = true;
        jumpHoldTimer = 0f;

        wallJumpTimer = wallJumpCooldown;

        touchingLeftWall = false;
        touchingRightWall = false;
    }

    private void CheckGround()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 origin = new Vector2(
            bounds.center.x,
            bounds.min.y
        );

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );

        isGrounded = hit.collider != null;
    }

    private void CheckWalls()
    {
        Bounds bounds = playerCollider.bounds;
        Vector2 center = bounds.center;

        float distance = bounds.extents.x + wallCheckDistance;

        RaycastHit2D leftHit = Physics2D.Raycast(
            center,
            Vector2.left,
            distance,
            groundLayer
        );

        RaycastHit2D rightHit = Physics2D.Raycast(
            center,
            Vector2.right,
            distance,
            groundLayer
        );

        touchingLeftWall = leftHit.collider != null;
        touchingRightWall = rightHit.collider != null;
    }

    private void ApplyGravity()
    {
        if (rb.velocity.y < 0f)
        {
            rb.gravityScale = fallMultiplier;
        }
        else
        {
            rb.gravityScale = 1f;
        }
    }

    private IEnumerator Dash()
    {
        isDashing = true;
        canDash = false;

        Vector2 dashDirection = movementInput;

        if (dashDirection.magnitude < 0.1f)
            dashDirection = Vector2.right;

        dashDirection.Normalize();

        float oldGravity = rb.gravityScale;

        rb.gravityScale = 0f;
        rb.velocity = dashDirection * dashSpeed;

        yield return new WaitForSeconds(dashTime);

        rb.gravityScale = oldGravity;
        rb.velocity *= 0.2f;

        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);

        canDash = true;
    }

    private void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();

        if (col == null)
            return;

        Bounds bounds = col.bounds;

        Gizmos.color = Color.green;

        Vector3 groundStart = new Vector3(
            bounds.center.x,
            bounds.min.y,
            0f
        );

        Gizmos.DrawLine(
            groundStart,
            groundStart + Vector3.down * groundCheckDistance
        );

        Gizmos.color = Color.blue;

        Gizmos.DrawLine(
            bounds.center,
            bounds.center + Vector3.left *
            (bounds.extents.x + wallCheckDistance)
        );

        Gizmos.DrawLine(
            bounds.center,
            bounds.center + Vector3.right *
            (bounds.extents.x + wallCheckDistance)
        );
    }
}