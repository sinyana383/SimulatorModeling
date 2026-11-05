using UnityEngine;
using UnityEngine.InputSystem;

// Сила суммарная, на корень Drone
[RequireComponent(typeof(Rigidbody))]
public class DroneLift : MonoBehaviour
{
    [SerializeField, Min(0f)] private float climbAcceleration = 7f;

    private Rigidbody body;

    // ускорение, м/с^2 — по нему крутятся винты модели (PropellerSpin)
    public float Acceleration { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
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

        // -Physics.gravity.y вместо 9.81: висим при любой гравитации. Max(0) — моторы вниз не тянут
        float acceleration = Mathf.Max(0f, -Physics.gravity.y + climb * climbAcceleration);
        Acceleration = acceleration;
        // Relative — Vector3.up в осях корпуса: наклонил дрон — наклонилась и тяга, появилась горизонтальная часть
        body.AddRelativeForce(Vector3.up * acceleration, ForceMode.Acceleration);
    }
}
