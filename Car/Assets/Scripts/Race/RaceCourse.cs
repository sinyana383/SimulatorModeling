using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Трасса из рамок с развилкой (по образцу GateCourse из проекта Dron):
    /// рамки проходятся по порядку, в направлении forward; на развилке первая проехавшая рамка выбирает маршрут —
    /// простой (широкая пологая дорога, +1 за рамку) или сложный (узкая, крутая и высокая, +3 за рамку).
    /// Рамки другого маршрута после выбора гаснут. Касание перекладины — минус очко и красная рамка.
    /// Финишная рамка даёт бонус и останавливает время.
    /// </summary>
    public sealed class RaceCourse : MonoBehaviour
    {
        private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
        private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
        private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);
        private static readonly Color TouchedColor = new Color(0.9f, 0.2f, 0.2f);
        private static readonly Color ClosedColor = new Color(0.3f, 0.3f, 0.33f);

        [SerializeField] private Rigidbody _vehicle;
        [SerializeField] private RaceGate[] _gates;
        [SerializeField] private RaceScore _score;
        [SerializeField] private KartCrash _crash;
        [SerializeField] private int _finishBonus = 5;
        [SerializeField] private int _touchPenalty = 1;
        [Tooltip("м/с: быстрее — картинг тронулся, время пошло.")]
        [SerializeField] private float _startSpeed = 1f;
        [Tooltip("После финиша картинг плавно тормозится этим затуханием Rigidbody (1/с), чтобы не укатился с площадки.")]
        [SerializeField] private float _finishDamping = 1.5f;

        private int _step;          // номер последней пройденной рамки
        private bool _running;

        public RaceRoute Route { get; private set; } = RaceRoute.Shared;   // Shared — маршрут ещё не выбран
        public bool RouteChosen => Route != RaceRoute.Shared;
        public int Passed { get; private set; }
        public int Touches { get; private set; }
        public bool Finished { get; private set; }
        public float Elapsed { get; private set; }
        private bool Crashed => _crash != null && _crash.Destroyed;

        /// <summary>Сколько рамок на выбранном маршруте (до выбора — только общие).</summary>
        public int TotalOnRoute
        {
            get
            {
                int n = 0;
                foreach (RaceGate g in _gates)
                    if (g.Route == RaceRoute.Shared || (RouteChosen && g.Route == Route)) n++;
                return n;
            }
        }

        private void Awake()
        {
            foreach (RaceGate gate in _gates) gate.Bind(this);
            RefreshColors();
        }

        private void Update()
        {
            if (Finished || Crashed) return;
            if (!_running && _vehicle.linearVelocity.magnitude > _startSpeed) _running = true;
            if (_running) Elapsed += Time.deltaTime;
        }

        private bool IsOpen(RaceGate g) => g.Route == RaceRoute.Shared || !RouteChosen || g.Route == Route;
        private bool IsNext(RaceGate g) => !g.Passed && g.Order == _step + 1 && IsOpen(g);

        public void OnGateEntered(RaceGate gate, Rigidbody body)
        {
            if (body != _vehicle || Finished || Crashed || !IsNext(gate)) return;
            // Засчитываем только проезд вперёд, сквозь проём по направлению рамки
            if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

            if (gate.Route != RaceRoute.Shared && !RouteChosen) Route = gate.Route;

            _step = gate.Order;
            _running = true;
            gate.MarkPassed();
            Passed++;
            _score.Add(gate.Points, gate.IsFinish ? "Финишная рамка" : $"Рамка {Passed}");

            if (gate.IsFinish)
            {
                Finished = true;
                _score.Add(_finishBonus, "Финиш");
                _vehicle.linearDamping = _finishDamping;
                Debug.Log($"Финиш: {_score.Score} очков за {Elapsed:F2} с, маршрут {Route}, касаний {Touches}");
            }
            RefreshColors();
        }

        public void OnGateTouched(RaceGate gate, Rigidbody body)
        {
            if (body != _vehicle || Finished || Crashed) return;
            Touches++;
            gate.MarkTouched();
            _score.Add(-_touchPenalty, "Касание рамки");
            RefreshColors();
        }

        private void RefreshColors()
        {
            foreach (RaceGate g in _gates)
            {
                Color c = g.Passed ? (g.Touched ? TouchedColor : PassedColor)
                    : IsNext(g) ? NextColor
                    : IsOpen(g) ? PendingColor
                    : ClosedColor;
                g.SetColor(c);
            }
        }
    }
}
