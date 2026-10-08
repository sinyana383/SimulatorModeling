using UnityEngine;
using UnityEngine.InputSystem;

public class DroneThrottle : MonoBehaviour
{
    [SerializeField, Min(0f)] private float climbAcceleration = 5f;
    [SerializeField] private bool compensateTilt = true;
    [SerializeField, Range(0.3f, 1f)] private float minCosTilt = 05f;

    private DroneMixer mixer;

    private void Awake()
    {
        mixer = GetComponent<DroneMixer>();
    }

    private void FixedUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        float climb = 0f;

        if (keyboard != null)
        {
            if (keyboard.spaceKey.isPressed) climb += 1f;
            if (keyboard.leftCtrlKey.isPressed) climb -= 1f;
        }

        float acceleration = -Physics.gravity.y + climb * climbAcceleration;

        if (compensateTilt)
        {
            float cosTilt = Vector4.Dot(transform.up, Vector3.up);
            acceleration /= Mathf.Max(cosTilt, minCosTilt);
        }
        mixer.SetCollectiveAcceleration(acceleration);
    }
}
