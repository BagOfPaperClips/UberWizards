using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{

    Animator animator;
    PlayerMovement movement;
    SpriteRenderer spriteRenderer;

    void Awake()
    {
        animator = GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // running anim
        animator.SetBool("isRunning", movement.moveInput != 0);

        // turning around (using the Flip X thing in the Sprite Renderer)
        spriteRenderer.flipX = movement.facing == -1;

        animator.SetBool("isJumping", !movement.IsGrounded());


    }

    public void PlayCastAnimation(string spellname)
    {
        animator.SetTrigger(spellname);
    }

}
