using UnityEngine;
using UnityEngine.InputSystem;


[RequireComponent(typeof(Rigidbody))]
public class DroneManualAttitude : MonoBehaviour
{
    [SerializeField, Min(0f)] private float pitchAcceleration = 4f; //x
    [SerializeField, Min(0f)] private float rollAcceleration = 4f;  //z
    [SerializeField, Min(0f)] private float yawAcceleration = 2f;   //y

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

        
        Vector3 angularAcceleration = new Vector3(
            pitch * pitchAcceleration,
            yaw * yawAcceleration,
            roll * rollAcceleration);
        
        body.AddRelativeTorque(angularAcceleration, ForceMode.Acceleration);
    }
}
