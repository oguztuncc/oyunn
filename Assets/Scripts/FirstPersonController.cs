using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 5f;
    public float dashSpeed = 20f;
    public float dashDuration = 0.2f;
    public float gravity = -9.81f;

    [Header("Look Settings")]
    public Transform playerCamera;
    public float mouseSensitivity = 0.2f;
    public float maxLookAngle = 80f;

    [Header("Throw Settings")]
    public GameObject throwablePrefab;
    public float throwForce = 15f;
    public Transform throwPoint;

    private CharacterController characterController;
    private float verticalRotation = 0f;
    private Vector3 velocity;

    // Dash state
    private bool isDashing;
    private float dashTime;
    private Vector3 dashDirection;

    private int startupFrames = 0;
    private const int STARTUP_FRAME_SKIP = 5; // skip first 5 frames of mouse input

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        startupFrames = 0;

        // Reset camera rotation cleanly
        verticalRotation = 0f;
        if (playerCamera != null)
            playerCamera.localRotation = Quaternion.identity;
        transform.rotation = Quaternion.identity;

        if (throwPoint == null && playerCamera != null)
            throwPoint = playerCamera;
    }

    void Update()
    {
        startupFrames++;
        if (startupFrames <= STARTUP_FRAME_SKIP)
        {
            // Flush mouse delta without applying it — prevents Input System
            // accumulated movements from spinning the camera on first frames
            if (Mouse.current != null) Mouse.current.delta.ReadValue();
            return;
        }

        HandleMouseLook();
        
        if (isDashing)
        {
            HandleDash();
        }
        else
        {
            HandleMovement();
            
            if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame)
            {
                StartDash();
            }
        }

        HandleThrow();
    }

    void HandleMouseLook()
    {
        if (playerCamera == null || Mouse.current == null) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity;
        float mouseY = mouseDelta.y * mouseSensitivity;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -maxLookAngle, maxLookAngle);

        playerCamera.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleMovement()
    {
        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
        }

        Vector3 move = transform.right * moveX + transform.forward * moveZ;
        if (move.magnitude > 1f) move.Normalize(); // Normalize for diagonal movement

        if (move.sqrMagnitude > 0.01f)
        {
            Debug.Log($"Moving: {move}");
        }

        characterController.Move(move * walkSpeed * Time.deltaTime);

        // Gravity
        if (characterController.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        if (velocity.y < -20f) velocity.y = -20f; // Clamp terminal velocity to prevent horizontal lock
        characterController.Move(velocity * Time.deltaTime);
    }

    void StartDash()
    {
        float moveX = 0f;
        float moveZ = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) moveZ += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) moveZ -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) moveX += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) moveX -= 1f;
        }
        
        Vector3 inputDir = transform.right * moveX + transform.forward * moveZ;
        
        // If no input, dash forward
        if (inputDir.magnitude < 0.1f)
            inputDir = transform.forward;
            
        dashDirection = inputDir.normalized;
        isDashing = true;
        dashTime = 0f;
    }

    void HandleDash()
    {
        dashTime += Time.deltaTime;
        if (dashTime < dashDuration)
        {
            characterController.Move(dashDirection * dashSpeed * Time.deltaTime);
        }
        else
        {
            isDashing = false;
        }
    }

    void HandleThrow()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && throwablePrefab != null && throwPoint != null)
        {
            // Spawn 1.5f units forward to safely clear the CharacterController's radius (0.5) + skin width
            GameObject projectile = Instantiate(throwablePrefab, throwPoint.position + throwPoint.forward * 1.5f, throwPoint.rotation);
            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = throwPoint.forward * throwForce;
                Debug.Log($"Thrown object at: {projectile.transform.position} with velocity: {rb.linearVelocity}");
            }
        }
    }
}
