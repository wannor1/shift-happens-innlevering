using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Movement : MonoBehaviour
{
    [Header("Movement")]
    public float speed = 5f;
    [Min(1f)] public float sprintMultiplier = 1.6f;
    public float groundAcceleration = 35f;
    public float airAcceleration = 10f;

    [Header("Jump and gravity")]
    public float jumpSpeed = 5f;
    public float gravity = -15f;

    [Header("Pushable objects")]
    public float pushForce = 5f;
    public float maximumPushSpeed = 2.5f;

    public bool canMove = true;

    private CharacterController playerController;
    private Transform playerCamera;
    private Vector3 horizontalVelocity;
    private float verticalVelocity;

    public void SetCanMove(bool value)
    {
        // Fjerner restfart når spilleren setter seg ved datamaskinen.
        canMove = value;
        if (!canMove)
        {
            horizontalVelocity = Vector3.zero;
        }
    }

    public void ResetVelocity()
    {
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }

    void Start()
    {
        // Henter komponentene som brukes til kollisjon og kamerastyrt bevegelse.
        playerController = GetComponent<CharacterController>();
        playerCamera = Camera.main.transform;
    }

    void Update()
    {
        // Leser input, regner ut farten og flytter spilleren én gang per frame.
        Vector2 movementInput = Vector2.zero;
        bool jumpPressed = false;

        if (canMove)
        {
            movementInput = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
            );

            jumpPressed = Input.GetKeyDown(KeyCode.Space);
        }

        UpdateHorizontalMovement(movementInput);
        UpdateVerticalMovement(jumpPressed);

        // Sprint påvirker bare flyttingen i denne rammen, uten å øke gangfarten som lagres.
        bool sprintHeld = canMove && Input.GetKey(KeyCode.LeftShift);
        Vector3 finalVelocity =
            GetHorizontalFrameVelocity(sprintHeld) + Vector3.up * verticalVelocity;

        CollisionFlags collisions = playerController.Move(
            finalVelocity * Time.deltaTime
        );

        if ((collisions & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }
    }

    Vector3 GetHorizontalFrameVelocity(bool sprintHeld)
    {
        return canMove && sprintHeld
            ? horizontalVelocity * Mathf.Max(1f, sprintMultiplier)
            : horizontalVelocity;
    }

    void UpdateHorizontalMovement(Vector2 movementInput)
    {
        // Gjør WASD-input til bevegelse i retningen kameraet peker.
        Vector3 cameraForward = playerCamera.forward;
        Vector3 cameraRight = playerCamera.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 movementDirection =
            cameraForward * movementInput.y +
            cameraRight * movementInput.x;

        movementDirection = Vector3.ClampMagnitude(movementDirection, 1f);

        Vector3 wantedVelocity = movementDirection * speed;
        float acceleration = playerController.isGrounded
            ? groundAcceleration
            : airAcceleration;

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            wantedVelocity,
            acceleration * Time.deltaTime
        );
    }

    void UpdateVerticalMovement(bool jumpPressed)
    {
        // Holder spilleren på bakken og styrer hopping og tyngdekraft i luften.
        if (playerController.isGrounded)
        {
            if (verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            if (jumpPressed)
            {
                verticalVelocity = jumpSpeed;
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Gir en kontrollert dytt til fysiske objekter spilleren går inn i.
        Rigidbody hitRigidbody = hit.collider.attachedRigidbody;

        if (hitRigidbody == null || hitRigidbody.isKinematic)
        {
            return;
        }

        Vector3 pushDirection = new Vector3(
            hit.moveDirection.x,
            0f,
            hit.moveDirection.z
        );

        if (pushDirection.sqrMagnitude < 0.01f)
        {
            return;
        }

        pushDirection.Normalize();

        float speedInPushDirection = Vector3.Dot(
            hitRigidbody.linearVelocity,
            pushDirection
        );

        if (speedInPushDirection < maximumPushSpeed)
        {
            hitRigidbody.AddForce(
                pushDirection * pushForce * Time.deltaTime,
                ForceMode.Impulse
            );
        }
    }
}
