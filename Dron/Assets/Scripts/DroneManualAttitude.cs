using UnityEngine;
using UnityEngine.InputSystem;

// Занятие 4. Ручное управление тремя осями: клавиши дают угловое ускорение (момент), а не угол.
// W/S — тангаж (вокруг X), A/D — крен (вокруг Z), Q/E — рыскание (вокруг Y)
[RequireComponent(typeof(Rigidbody))]
public class DroneManualAttitude : MonoBehaviour
{
    [SerializeField, Min(0f)] private float pitchAcceleration = 4f;
    [SerializeField, Min(0f)] private float rollAcceleration = 4f;
    [SerializeField, Min(0f)] private float yawAcceleration = 2f;

    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        float pitch = (keyboard.wKey.isPressed ? 1f : 0f)
            - (keyboard.sKey.isPressed ? 1f : 0f);
        float roll = (keyboard.aKey.isPressed ? 1f : 0f)
            - (keyboard.dKey.isPressed ? 1f : 0f);
        float yaw = (keyboard.eKey.isPressed ? 1f : 0f)
            - (keyboard.qKey.isPressed ? 1f : 0f);

        // Порядок компонент X, Y, Z = pitch, yaw, roll (не как порядок клавиш)
        Vector3 angularAcceleration = new Vector3(
            pitch * pitchAcceleration,
            yaw * yawAcceleration,
            roll * rollAcceleration);
        // Relative — момент в осях корпуса: после разворота W всё равно опускает нос дрона
        body.AddRelativeTorque(angularAcceleration, ForceMode.Acceleration);
    }
}
