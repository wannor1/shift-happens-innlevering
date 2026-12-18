using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;

    private void LateUpdate()
    {
        transform.rotation = playerCamera.rotation;
    }
}
