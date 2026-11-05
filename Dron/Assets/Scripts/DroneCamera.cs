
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

    // Вид от первого лица (C): камера стоит на носу дрона и поворачивается вместе с корпусом, как у FPV-дрона
    [Header("First Person (C)")]
    [SerializeField] private Transform firstPersonAnchor;      // пустой объект на носу дрона
    // Наклон камеры вверх, как у настоящих FPV: в полёте вперёд нос опущен (~30°), без наклона видно только землю
    [SerializeField] private float firstPersonUpTilt = 15f;
    // Ближняя плоскость отсечения: на носу камера в 0.3 м (по умолчанию) «срезала» бы близкие перекладины
    [SerializeField] private float firstPersonNearClip = 0.05f;

    // «Палка» камеры не проходит сквозь стены: если между дроном и камерой есть препятствие (потолок коридора,
    // стена, здание), камера подъезжает ближе. Перекладины рамок и триггеры не считаются — они тонкие
    [Header("Collision")]
    [SerializeField] private float collisionRadius = 0.25f;     // м, «толщина» камеры
    [SerializeField] private LayerMask collisionMask = ~0;

    private float yaw;
    private float pitch;
    private float distance;
    private bool firstPerson;
    private readonly RaycastHit[] armHits = new RaycastHit[16];
    private Camera viewCamera;
    private float thirdPersonNearClip;

    public bool FirstPerson => firstPerson;

    private void Start()
    {
        viewCamera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
        if (viewCamera != null) thirdPersonNearClip = viewCamera.nearClipPlane;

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

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame && firstPersonAnchor != null)
            SetFirstPerson(!firstPerson);

        Mouse mouse = Mouse.current;

        // В виде от первого лица мышь камерой не крутит — смотрим туда, куда смотрит нос
        if (mouse != null && !firstPerson)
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

        // Риг продолжает следовать за дроном и в виде от первого лица — при возврате камера сразу на месте
        if (firstPerson)
        {
            // LateUpdate идёт после интерполяции Rigidbody, поэтому положение носа плавное, без дрожания
            cameraTransform.SetPositionAndRotation(
                firstPersonAnchor.position,
                firstPersonAnchor.rotation * Quaternion.Euler(-firstPersonUpTilt, 0f, 0f));
            return;
        }

        // Препятствие ближе выбранной дистанции — камера сразу перед ним (без сглаживания, иначе на кадр видно
        // сквозь стену); препятствие исчезло — плавно отъезжаем обратно
        float allowed = Mathf.Min(distance, ArmLength(distance));
        if (allowed < -cameraTransform.localPosition.z)
        {
            cameraTransform.localPosition = new Vector3(0f, 0f, -allowed);
            return;
        }

        cameraTransform.localPosition = Vector3.Lerp(
            cameraTransform.localPosition,
            new Vector3(0f, 0f, -allowed),
            zoomSmoothness * Time.deltaTime
        );
    }

    // Насколько можно отодвинуть камеру назад от центра рига, пока она не упрётся во что-то.
    // SphereCast — «толстый луч» радиуса collisionRadius из центра рига туда, где должна стоять камера
    private float ArmLength(float wanted)
    {
        Vector3 origin = cameraPivot.position;
        Vector3 direction = -cameraPivot.forward;
        int count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, armHits, wanted,
            collisionMask, QueryTriggerInteraction.Ignore);

        float nearest = wanted;
        for (int i = 0; i < count; i++)
        {
            Collider hit = armHits[i].collider;
            // Сам дрон и перекладины рамок пропускаем; distance = 0 — сфера уже внутри коллайдера на старте
            if (hit.transform.IsChildOf(target) || hit.GetComponentInParent<Gate>() != null) continue;
            if (armHits[i].distance <= 0f) continue;
            nearest = Mathf.Min(nearest, armHits[i].distance);
        }
        return Mathf.Max(nearest, minDistance * 0.5f);
    }

    private void SetFirstPerson(bool value)
    {
        firstPerson = value;
        if (viewCamera != null)
            viewCamera.nearClipPlane = firstPerson ? firstPersonNearClip : thirdPersonNearClip;

        if (firstPerson) return;

        // Обратно к виду от третьего лица: камера снова «на палке» за дроном, без плавного вылета с носа
        cameraTransform.localRotation = Quaternion.identity;
        cameraTransform.localPosition = new Vector3(0f, 0f, -distance);
    }
}
