using UnityEngine;

namespace SimulationCourse
{
    /// <summary>К какому маршруту относится рамка.</summary>
    public enum RaceRoute { Shared, Easy, Hard }

    /// <summary>
    /// Рамка трассы — как в проекте Dron: триггер в проёме, перекладины — обычные (твёрдые) коллайдеры.
    /// Проезд засчитывает RaceCourse, касание перекладины ему сообщает RaceGateContact на картинге.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RaceGate : MonoBehaviour
    {
        [Tooltip("Порядковый номер на трассе: 1, 2, 3… У рамок разных маршрутов номера могут совпадать.")]
        [SerializeField] private int _order = 1;
        [SerializeField] private RaceRoute _route = RaceRoute.Shared;
        [Tooltip("Очки за проезд рамки.")]
        [SerializeField] private int _points = 1;
        [SerializeField] private bool _isFinish;
        [SerializeField] private Renderer[] _frame;

        private RaceCourse _course;

        public int Order => _order;
        public RaceRoute Route => _route;
        public int Points => _points;
        public bool IsFinish => _isFinish;
        public bool Passed { get; private set; }
        public bool Touched { get; private set; }

        public void Bind(RaceCourse course)
        {
            _course = course;
            GetComponent<BoxCollider>().isTrigger = true;
        }

        public void SetColor(Color color)
        {
            foreach (Renderer part in _frame)
                if (part != null) part.material.color = color;
        }

        public void MarkPassed() => Passed = true;
        public void MarkTouched() => Touched = true;

        public void ReportTouch(Rigidbody body)
        {
            if (_course != null) _course.OnGateTouched(this, body);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_course == null || other.attachedRigidbody == null) return;
            _course.OnGateEntered(this, other.attachedRigidbody);
        }
    }
}
