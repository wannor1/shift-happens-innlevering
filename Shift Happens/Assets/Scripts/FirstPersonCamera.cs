using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    public Transform playerCamera;
    public float mouseSensitivity = 2f;
    public bool canLook = true;

    private float verticalRotation = 0f;
    private float horizontalRotation = 0f;
    private bool skipLookFrame;

    public void SetCanLook(bool value)
    {
        // Unngår et kamerahopp når musepekeren låses igjen etter PC-bruk.
        canLook = value;
        skipLookFrame = true;
    }

    public void RestoreLook(Quaternion rotation)
    {
        Vector3 angles = rotation.eulerAngles;
        verticalRotation = Mathf.DeltaAngle(0f, angles.x);
        horizontalRotation = angles.y;
        playerCamera.localRotation = rotation;
        skipLookFrame = true;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Musen brukes av skrivebordet mens datamaskinen er åpen.
        if (!canLook || skipLookFrame)
        {
            skipLookFrame = false;
            return;
        }

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -90f, 90f);

        horizontalRotation += mouseX;

        playerCamera.localRotation = Quaternion.Euler(
            verticalRotation, // roterer rundt X → ser opp/ned
            horizontalRotation, // roterer rundt Y → ser venstre/høyre
            0f
        );
    }
}
