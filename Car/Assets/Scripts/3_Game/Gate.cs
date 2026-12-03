using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Ворота-триггер. Сообщает трассе, когда через него проехал картинг.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Gate : MonoBehaviour
    {
        private GateCourse _course;
        private int _index;

        public void Init(GateCourse course, int index)
        {
            _course = course;
            _index = index;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_course == null) return;
            if (other.attachedRigidbody != null && other.attachedRigidbody.GetComponent<KartController>() != null)
                _course.OnGateEntered(_index);
        }
    }
}
