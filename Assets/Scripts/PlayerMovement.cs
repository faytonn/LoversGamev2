using UnityEngine;
using UnityEngine.InputSystem;

// Top-down (bird's-eye) 8-direction movement.
// WASD or arrow keys. Two keys at once = diagonal (e.g. W + D = northeast).
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] float moveSpeed = 5f;

    // Turned off by the game during dialogue, minigames, menus and cutscenes.
    public bool canMove = true;

    // Optional: walk/idle animation (used by the main game, not needed for the test box).
    public LoversGame.CharacterAnim anim;

    // When the game wants arrow keys for something else (e.g. dancing), set this to false.
    public bool useArrowKeys = true;

    Rigidbody2D rb;
    Vector2 moveInput;
    bool scripted;

    public float MoveSpeed { get { return moveSpeed; } set { moveSpeed = value; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;          // top-down: nothing falls
        rb.freezeRotation = true;      // don't spin when bumping walls
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    // Cutscenes move the player by hand: physics is paused meanwhile.
    public void SetScripted(bool on)
    {
        scripted = on;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = !on;
        moveInput = Vector2.zero;
    }

    void Update()
    {
        if (scripted) return;

        Keyboard kb = Keyboard.current;
        if (kb == null || !canMove) { moveInput = Vector2.zero; }
        else
        {
            float x = 0f, y = 0f;
            bool arrows = useArrowKeys;
            if (kb.dKey.isPressed || (arrows && kb.rightArrowKey.isPressed)) x += 1f;
            if (kb.aKey.isPressed || (arrows && kb.leftArrowKey.isPressed))  x -= 1f;
            if (kb.wKey.isPressed || (arrows && kb.upArrowKey.isPressed))    y += 1f;
            if (kb.sKey.isPressed || (arrows && kb.downArrowKey.isPressed))  y -= 1f;

            // Normalize so diagonals aren't faster than straight movement.
            moveInput = new Vector2(x, y).normalized;
        }

        if (anim != null)
        {
            anim.Moving = moveInput.sqrMagnitude > 0f;
            if (anim.Moving) anim.Face(moveInput);
        }
    }

    void FixedUpdate()
    {
        if (scripted) return;
        rb.linearVelocity = moveInput * moveSpeed;
    }
}
