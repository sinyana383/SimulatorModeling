using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Занятие 5. Стабилизатор: «пружина» по углу наклона + «амортизатор» по угловой скорости наклона.
// Работает в двух сценах: с DroneMixer (моторный дрон) момент идёт через микшер,
// без него (дрон из занятий 4–5) — сразу на Rigidbody через AddTorque.
// T включает/выключает стабилизацию — чтобы сравнить поведение
public class DroneAutoLevel : MonoBehaviour
{
    [SerializeField, Min(0f)] private float returnGain = 8f;
    [SerializeField, Min(0f)] private float dampingGain = 3f;
    [SerializeField] private bool stabilize = true;

    private DroneMixer mixer;
    private Rigidbody body;

    public bool Stabilizing => stabilize;

    private void Awake()
    {
        mixer = GetComponent<DroneMixer>();
        body = GetComponent<Rigidbody>();
    }

    // Нажатие клавиши (wasPressedThisFrame) читаем в Update: в FixedUpdate его можно пропустить
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.tKey.wasPressedThisFrame) stabilize = !stabilize;
    }

    private void FixedUpdate()
    {
        if (!stabilize) return;
        // Перевёрнутый дрон (наклон > 90°) — граница модели: ось поворота не определена
        if (Vector3.Dot(transform.up, Vector3.up) <= 0f) return;

        // Кратчайший поворот от оси up корпуса к вертикали; его ось ⟂ up, поэтому рыскание не трогаем
        Quaternion error = Quaternion.FromToRotation(transform.up, Vector3.up);

        error = Quaternion.Normalize(error);
        error.ToAngleAxis(out float angleDegrees, out Vector3 axis);

        if (angleDegrees > 180f) angleDegrees -= 360f;

        float angleRadians = angleDegrees * Mathf.Deg2Rad;
        // Тормозим только вращение, меняющее наклон; вращение вокруг up (Q/E) оставляем пилоту
        Vector3 tiltVelocity = Vector3.ProjectOnPlane(body.angularVelocity, transform.up);
        Vector3 correction = axis * (angleRadians * returnGain)
                             - tiltVelocity * dampingGain;

        // axis и angularVelocity — в мировых осях, поэтому AddTorque, а не AddRelativeTorque
        if (mixer != null)
            mixer.AddAngularAcceleration(transform.InverseTransformDirection(correction));
        else
            body.AddTorque(correction, ForceMode.Acceleration);
    }
}
