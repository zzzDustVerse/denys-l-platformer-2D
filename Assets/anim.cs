
using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public float speed = 5f;

    void Update()
    {
        // Get horizontal input
        float horizontal = Input.GetAxisRaw("Horizontal");

        // Idle and walking animation
        animator.SetFloat("Speed", Mathf.Abs(horizontal));

        // Flip sprite
        if (horizontal > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (horizontal < 0)
        {
            spriteRenderer.flipX = true;
        }

        // Move horizontally only
        transform.Translate(
            Vector3.right * horizontal * speed * Time.deltaTime
        );
    }
}
