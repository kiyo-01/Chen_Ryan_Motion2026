using System.Collections;
using System.Collections.Generic;
using System.Xml.Schema;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public Rigidbody2D rb;
    //horizontal move stuff
    public float maxSpeed = 5f;
    public float accelTime = 0.5f;
    private float accel;
    public float deccelTime = 0.5f;
    private float deccel;
    public Vector2 playerInput = new Vector2();
    //vertical jump stuff
    public float apexJHeight = 4f;
    public float apexJTime = 0.4f;
    private float initialJVelo = 20f;
    private float gravity;
    private bool wasJTriggered = false;
    public float terminalSpeed = -10f;
    //coyote time
    public float coyoteTime = 0.15f;
    private float lastGrounded;
    //dashing stuff
    public float dashSpeed = 5f;
    public float dashDuration = 0.2f;
    private float timeDashing = 0f;
    //flip stuff
    public float flipDegrees = 360f;
    private bool isFlipping = false;
    //jump buffer
    public float jumpBufferTime = 0.15f;
    private float jumpBufferCounter = 0f;

    public float groundCheckDistance = 1f;
    public LayerMask groundLayer;

    private FacingDirection lastFacingDirection = FacingDirection.left;

    public enum FacingDirection
    {
        left, right
    }

    public enum VisualState
    {
        idle, walking, jumping
    }
    private VisualState currentVisualState = VisualState.idle;
    private bool isDashing = false;
    private bool dashTriggered = false; //the exact moment the player starts to dash

    public UnityEvent<VisualState> onVisualStateChange;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        accel = maxSpeed / accelTime;
        deccel = maxSpeed / deccelTime;
        gravity = -2 * apexJHeight / (apexJTime * apexJTime);
        initialJVelo = 2 * apexJHeight / apexJTime;
    }

    void FixedUpdate()
    {
        //The input from the player needs to be determined and then passed in the to the MovementUpdate which should
        //manage the actual movement of the character.

        //check if the player is pressing left or right and set the playerInput accordingly
        if (Keyboard.current.aKey.isPressed)
        {
            playerInput.x = -1;
        }
        else if (Keyboard.current.dKey.isPressed)
        {
            playerInput.x = 1;
        }
        else
        {
            playerInput.x = 0;
        }
        MovementUpdate(playerInput);
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            //wasJTriggered = true;
            jumpBufferCounter = jumpBufferTime;
        }

        if (Keyboard.current.sKey.wasPressedThisFrame)
        {
            gravity *= 2;
        } 
        else if (Keyboard.current.sKey.wasReleasedThisFrame)
        {
                gravity /= 2;
        }
        
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            isDashing = true;
            dashTriggered = true;
        }

        if(jumpBufferCounter > 0f)
        {
            //track time since jump buffered
            jumpBufferCounter -= Time.deltaTime;
        }

        StateUpdate();
    }

    private void StateUpdate()
    {
        bool isWalking = IsWalking();
        bool isGrounded = IsGrounded();

        switch (currentVisualState)
        {
            case VisualState.idle:
                //do stuff because the player is idle
                if (isWalking)
                {
                    currentVisualState = VisualState.walking;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jumping;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;

            case VisualState.walking:
                //do stuff because the player is walking
                if (!isWalking)
                {
                    currentVisualState = VisualState.idle;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jumping;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;

            case VisualState.jumping:
                //do stuff because the player is jumping
                if (isGrounded)
                {
                    if (isWalking)
                    {
                        currentVisualState = VisualState.walking;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                    else
                    {
                        currentVisualState = VisualState.idle;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                }
                break;
        }
    }


    private void MovementUpdate(Vector2 playerInput)
    {
        Vector2 newVelocity = rb.linearVelocity;

        if (!isDashing)
        {
            newVelocity = WalkUpdate(playerInput, newVelocity);
        }
        else
        {
            if (dashTriggered)
            { 
                if (lastFacingDirection == FacingDirection.left)
                {
                    newVelocity.x = -dashSpeed;
                }
                else
                {
                    newVelocity.x = dashSpeed;
                }
                dashTriggered = false;
            }
            timeDashing += Time.deltaTime;
            
            if (timeDashing >= dashDuration)
            {
                timeDashing = 0f;
                isDashing = false;
            }
        }
        rb.linearVelocity = newVelocity;
    }

    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 newVelocity)
    {
        if (playerInput.x != 0)
        {
            //if moving in opposite direction of input, carry the speed to the opposite direction
            if (playerInput.x * newVelocity.x < 0f)
            {
                newVelocity.x = -newVelocity.x;
            }

            //accelerate the player in the direction of the input
            newVelocity.x += playerInput.x * accel * Time.deltaTime;
            newVelocity.x = Mathf.Clamp(newVelocity.x, -maxSpeed, maxSpeed);
        }
        else
        {
            float changeInXVelocity = Mathf.Sign(newVelocity.x) * deccel * Time.deltaTime;
            //if the player is not pressing any input, slow down the player to a stop
            if (Mathf.Abs(changeInXVelocity) > Mathf.Abs(newVelocity.x))
            {
                newVelocity.x = 0f;
            }
            else
            {
                newVelocity.x -= changeInXVelocity;
            }
        }

        //if (Keyboard.current.wKey.wasPressedThisFrame && IsGrounded())
        //{
        //    newVelocity.y = initialJVelo;
        //}

        //apply the gravity that we calc over time
        newVelocity.y += gravity * Time.deltaTime;

        if (IsGrounded())
        {
            //remember last time player was grounded
            lastGrounded = Time.time;
            
            //reset jump flag so can jump again
            if (newVelocity.y <= 0f)
            {
                wasJTriggered = false;
            }
        }

        //max fall speed
        if (newVelocity.y < terminalSpeed)
        {
            newVelocity.y = terminalSpeed;
        }

        //allow jump if grounded within coyoteTime seconds
        bool canCJump = (Time.time - lastGrounded) <= coyoteTime;
        //set is jump buffered to true if...
        bool isJumpBuffered = jumpBufferCounter > 0f;

        //if the player provides the input for the jump, give initial jump velocity
        if (isJumpBuffered && canCJump && !wasJTriggered)
        {
            newVelocity.y = initialJVelo;
            wasJTriggered = true;
            jumpBufferCounter = 0f; //reset counter after you started jumping
            lastGrounded = -999f; //added to stop double jumping

            float totalAirTime = apexJTime * 2; //total time in the air is double the apex time
            float spinSpeed = flipDegrees / totalAirTime; //degrees per second
            isFlipping = true;

            float direction;
            if (lastFacingDirection == FacingDirection.left)
            {
                direction = 1f; //clockwise spin
            }
            else
            {
                direction = -1f; //counterclockwise spin
            }

            rb.angularVelocity = spinSpeed * direction; //spin, wee
        }
        else if (wasJTriggered)
        {
            wasJTriggered = false; //if you pressed jump in an invalid state, reset
        }

        if (isFlipping && IsGrounded() && newVelocity.y <= 0f || !isFlipping) //once done flipping and grounded, reset rotation
        {
            rb.angularVelocity = 0f;
            transform.rotation = Quaternion.identity;
            isFlipping = false;
        }

        return newVelocity;
    }

    public bool IsWalking()
    {
        //check if the player is moving (figured out you can just throw them into one
        //originally didnt have the 0.05f but it was too sensitive and would sometimes trigger when the player was not moving? wack
        return Mathf.Abs(rb.linearVelocity.x) > 0.05f;
    }
    public bool IsGrounded()
    {
        bool areWeGroundedNow = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance, groundLayer);
        //https://youtu.be/xH-x7YFS7vU?si=Vbr8rG3lbHd7Oukc
        //found a video for how to use layermask
        Debug.DrawLine(transform.position, transform.position + Vector3.down * groundCheckDistance, Color.red);

        return areWeGroundedNow;
    }

    public FacingDirection GetFacingDirection()
    {
        if(playerInput.x > 0)
        {
            lastFacingDirection = FacingDirection.right;
        }
        else if (playerInput.x < 0)
        {
            lastFacingDirection = FacingDirection.left;
        }

        return lastFacingDirection; //default direction
    }
}
