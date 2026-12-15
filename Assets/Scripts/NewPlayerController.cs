using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class NewPlayerController : MonoBehaviour
{
    // Debug.DrawRay(transform.position, Vector3.down * 1f, Color.red);

    public enum FacingDirection
    {
        left, right
    }

    [Header("References")]
    public Rigidbody2D body2D;

    [Header("Horizontal")]
    public float maxSpeed = 5f;
    public float accelerationTime = 0.25f;
    public float decelerationTime = 0.15f;

    [Header("Vertical")]
    public float apexHeight = 3f;
    public float apexTime = 0.5f;

    [Header("Ground Checking")]
    public Vector2 groundCheckOffset = new (0f, -0.65f);
    public Vector2 groundCheckSize = new(0.5f, 0.1f);
    public LayerMask groundCheckMask;

    public Vector2 wallCheckOffset = new(0.5f, 0f);
    public Vector2 wallCheckSize = new(0.5f, 0.1f);

    private float acceleration;
    private float deceleration;
    public Vector2 velocity;

    private float gravity;
    private float jumpVelocity;
    private float terminalVelocity;
    public float HorizontalWallJumpVelocity = 5;

    public FacingDirection facingDirection = FacingDirection.right;
    private bool isGrounded = false;
    private bool isJumping = false;
    public bool isTouchingWall;

    public bool justLeftWall;
    public bool justLeftGround;
    public bool isCoyoteTime;
    public float coyoteTimeWalk = 0.2f;
    public float coyoteTimeWallJump = 0.5f;

    public float dashTimer;
    public float maxDashHold = 2f;
    public float maxDashSpeed = 15f;
    public bool chargingDash;
    public bool dashing;

    public GameObject chargingMeter;
    public GameObject chargingVisuals;
    public float barMaxFill = 0.94f;

    private Keyboard keyboard;

    void Start()
    {
        body2D.gravityScale = 0;

        //defining acceleration and deceleration 
        acceleration = maxSpeed / accelerationTime;
        deceleration = maxSpeed / decelerationTime;

        //Calculating jumping variables
        gravity = -2 * apexHeight / Mathf.Pow(apexTime, 2);
        jumpVelocity = 2 * apexHeight / apexTime;
        terminalVelocity = -2 * jumpVelocity;

        keyboard = Keyboard.current;
    }

    void Update()
    {
        CheckForGround();//make sure player doesn't fall through ground
        CheckForWall();//make sure player doesn't fall through ground

        Vector2 playerInput = new();
        if (!dashing)
        { 
            if (keyboard.aKey.isPressed)//if player moves left...
            {
                //... update movement variables to reflect that.
                playerInput.x += -1;
                facingDirection = FacingDirection.left;
            }

            if (keyboard.dKey.isPressed)//if player moves right...
            {
                //... update movement variables to reflect that.
                playerInput.x += 1;
                facingDirection = FacingDirection.right;
            }

            if (keyboard.spaceKey.wasPressedThisFrame && !isJumping)//if the player presses space and hasn't jumped yet... 
            {
                if (isGrounded || isCoyoteTime || isTouchingWall)//... check if the player is touching the ground or has just left the ground... 
                {
                    isJumping = true;//... and update the flag for the rigid body, coninued in fixedUpdate
                }
            }

            //if (Keyboard.current.shiftKey.wasPressedThisFrame)
            //{
            //    chargingDash = true;
            //}

            if (Keyboard.current.shiftKey.isPressed)//if the player starts their long dash... 
            {
                if (velocity == Vector2.zero)//... and if the player isnt moving...
                {
                    chargingDash = true;//... begin charging...
                }
                else //... if not... 
                {
                    chargingDash = false;//... stop charging... 
                    dashTimer = 0;//... and reset the timer
                }

                if (chargingDash == true)//... if the player is charging their dash...
                {
                    if (dashTimer <= maxDashHold)//... and it's not fully charged...
                    {
                        dashTimer += Time.deltaTime;//... add to the timer, ...
                        chargingVisuals.transform.localScale = new Vector3(Mathf.Lerp(0, barMaxFill, dashTimer), 0.8f, 0);//... update charging visuals to reflect progress, ...
                        chargingVisuals.GetComponent<SpriteRenderer>().color = Color.red;//... and ensure the charging bar is red
                    }
                    else//... if the player is charging but their meter is fully charged... 
                    {
                        chargingVisuals.GetComponent<SpriteRenderer>().color = Color.green;//... change the color of the charging visual to green
                    }
                }
            }

            //if the player has begun their dash, activate the charging visuals
            if (dashTimer >= 0.1f)
            {
                chargingMeter.SetActive(true);
            }
            else
            {
                chargingMeter.SetActive(false);
            }

            if (Keyboard.current.shiftKey.wasReleasedThisFrame)//if the player releases their dash... 
            {
                if (dashTimer >= maxDashHold)//... and their charge meter was full... 
                {
                    dashing = true;//... begin dashing... 
                }
                dashTimer = 0;//... reset timer... 
                chargingDash = false;//... and stop changing the dash
            }
        }
        else//... if the player is dashing... 
        {
            if (Keyboard.current.anyKey.wasPressedThisFrame || isTouchingWall)//... if there's any player input or the player hits a wall... 
            {
                dashing = false;//... stop dashing
            }
        }

        if (dashing)
        {
            dash();//update the player position to reflect their dash
        }
        else
        {
            MovementUpdate(playerInput);//update the player position to reflect their movements
        }

        //checking if the player has just left the ground - coyote time
        if (IsGrounded())
        {
            justLeftGround = false;
        }
        else
        {
            if (justLeftGround == false)
            {
                StartCoroutine(beginCoyoteTime(coyoteTimeWalk));
                justLeftGround = true;
            }
        }

        //checking if the player has just left a wall - coyote time
        if (isTouchingWall)
        {
            justLeftWall = false;
        }
        else
        {
            if (justLeftWall == false)
            {
                StartCoroutine(beginCoyoteTime(coyoteTimeWallJump));
                justLeftWall = true;
            }
        }
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        if (playerInput.x != 0)//if the player is moving...
        {
            velocity.x += acceleration * playerInput.x * Time.deltaTime;//... update their velocity to reflect their movements... 
            velocity.x = Mathf.Clamp(velocity.x, -maxSpeed, maxSpeed);//... and clamp their velocity variable at their max speed
        }
        else//if the player is not moving... 
        {
            velocity.x = Mathf.MoveTowards(velocity.x, 0, deceleration * Time.deltaTime);//... decelerate
        }
    }
   
    public void dash()
    {
        //move player depending on which direction they're facing
        if (facingDirection == FacingDirection.left)
        {
            velocity.x += acceleration * -1 * Time.deltaTime;
        }
        else
        {
            velocity.x += acceleration * 1 * Time.deltaTime;
        }
        velocity.x = Mathf.Clamp(velocity.x, -maxDashSpeed, maxDashSpeed);//prevent them from going too fast

        isGrounded = true;//treat them as being grounded so that gravity doesn't affect them
    }

    private void FixedUpdate()
    {
        if (!isGrounded)//if the player is in the air... 
        {
            if (isTouchingWall && velocity.y < 0)//... and if the player is falling while touching a wall... 
            {
                velocity.y += (gravity / 2) * Time.fixedDeltaTime;//... apply gravity at half power 
            }
            else
            {
                velocity.y += gravity * Time.fixedDeltaTime;//... apply gravity at full power
            }
            velocity.y = Mathf.Clamp(velocity.y, terminalVelocity, velocity.y);//... and apply their teminal velocity so that they dont fall too fast
        }
        else//if the player is not in the air... 
        {
            velocity.y = 0;//... set their horizontal velocity to 0
        }

        if (isJumping)//if the player is jumping... 
        {
            isJumping = false;//... only let this code run once per jump... 
            velocity.y = jumpVelocity;// ... and apply jump velocity vector

            if (!isGrounded)//if the player is not jumping from off the ground (wall jumping)
            {

                if(Physics2D.OverlapBox(transform.position + (Vector3)wallCheckOffset * -1, wallCheckSize, 0, groundCheckMask))//check for wall on left
                {
                    velocity.x = HorizontalWallJumpVelocity;//apply force to the right
                }
                else if(Physics2D.OverlapBox(transform.position + (Vector3)wallCheckOffset, wallCheckSize, 0, groundCheckMask))//check for wall on right
                {
                    velocity.x = HorizontalWallJumpVelocity * -1;//apply force to the left
                }
            }
        }

        body2D.linearVelocity = velocity;//apply velocity to player
    }

    private void CheckForGround()
    {
        //check if the player is touching the ground layer
        isGrounded = Physics2D.OverlapBox(
            transform.position + (Vector3)groundCheckOffset,
            groundCheckSize,
            0,
            groundCheckMask);
    }

    private void CheckForWall()
    {

        if (facingDirection == FacingDirection.left)
        {
            isTouchingWall = Physics2D.OverlapBox(transform.position + (Vector3)wallCheckOffset * -1, wallCheckSize, 0, groundCheckMask);//check for wall on left
        }
        else
        {
            isTouchingWall = Physics2D.OverlapBox(transform.position + (Vector3)wallCheckOffset, wallCheckSize, 0, groundCheckMask);//check for wall on right
        }

    }

    IEnumerator beginCoyoteTime(float coyoteTime)
    {
        //enable the ability to jump for a short bit and then turn it off
        isCoyoteTime = true;
        yield return new WaitForSeconds(coyoteTime);
        isCoyoteTime = false;
    }

    public bool IsWalking()
    {
        return velocity.x != 0;
    }

    public bool IsGrounded()
    {
        return isGrounded;
    }

    public FacingDirection GetFacingDirection()
    {
        return facingDirection;
    }

    public void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + (Vector3)groundCheckOffset, groundCheckSize);
    }
}
