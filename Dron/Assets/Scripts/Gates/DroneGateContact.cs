using UnityEngine;

// Вешается на Drone. Перекладины рамки — обычные коллайдеры без Rigidbody, поэтому сообщение
// о столкновении получает дрон. Ищем Gate у родителя перекладины и сообщаем ему о касании
[RequireComponent(typeof(Rigidbody))]
public class DroneGateContact : MonoBehaviour
{
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        Gate gate = collision.collider.GetComponentInParent<Gate>();
        if (gate != null) gate.ReportTouch(body);
    }
}
