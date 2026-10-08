
using UnityEngine;
using UnityEngine.InputSystem;

public class DroneCamera : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform cameraTransform;

    [Header("Rotation")]
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 80f;

    [Header("Follow")]
    [SerializeField] private float followSpeed = 10f;

    [Header("Zoom")]
    [SerializeField] private float zoomSpeed = 0.01f;
    [SerializeField] private float zoomSmoothness = 10f;
    [SerializeField] private float minDistance = 2f;
    [SerializeField] private float maxDistance = 15f;

    private float yaw;
    private float pitch;
    private float distance;

    private void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = cameraPivot.localEulerAngles.x;

        if (pitch > 180f)
            pitch -= 360f;

        distance = Mathf.Clamp(
            -cameraTransform.localPosition.z,
            minDistance,
            maxDistance
        );
    }

    private void LateUpdate()
    {
        if (target == null || cameraPivot == null ||
            cameraTransform == null)
            return;

        Mouse mouse = Mouse.current;

        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();

                yaw += delta.x * sensitivity;
                pitch -= delta.y * sensitivity;

                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            float scroll = mouse.scroll.ReadValue().y;

            distance -= scroll * zoomSpeed;
            distance = Mathf.Clamp(
                distance,
                minDistance,
                maxDistance
            );
        }

        transform.position = Vector3.Lerp(
            transform.position,
            target.position,
            followSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        cameraPivot.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);

        cameraTransform.localPosition = Vector3.Lerp(
            cameraTransform.localPosition,
            new Vector3(0f, 0f, -distance),
            zoomSmoothness * Time.deltaTime
        );
    }
}
