using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Вешается на картинг (как DroneGateContact в проекте Dron). Перекладины рамки — коллайдеры без Rigidbody,
    /// поэтому сообщение о столкновении получает картинг: ищем RaceGate у родителя и сообщаем о касании.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RaceGateContact : MonoBehaviour
    {
        private Rigidbody _body;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            RaceGate gate = collision.collider.GetComponentInParent<RaceGate>();
            if (gate != null) gate.ReportTouch(_body);
        }
    }
}
