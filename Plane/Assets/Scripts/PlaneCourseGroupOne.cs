using UnityEngine;

// Маршрут: старт с полосы → рамки → посадка в зоне финиша (вторая полоса).
// Рамки можно проходить в любом порядке и пропускать: каждая пройденная даёт +1 и становится зелёной,
// жёлтая — ближайшая по маршруту из ещё не пройденных. Финиш — остановка в зоне посадки (+5).
// Время идёт с момента, когда самолёт тронулся, до финиша
public class PlaneCourseGroupOne : MonoBehaviour
{
    private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
    private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);

    [SerializeField] private Rigidbody _vehicle;
    [SerializeField] private PlaneGateGroupOne[] _gates;
    [SerializeField] private BoxCollider _landingZone;           // триггер-коробка над полосой посадки
    [SerializeField] private float _startSpeed = 1f;             // м/с: быстрее — тронулись, время пошло
    [SerializeField] private float _stopSpeed = 2f;              // м/с: медленнее в зоне посадки — сели
    [SerializeField] private PlaneScoreGroupOne _score;
    [SerializeField] private PlaneHealthGroupOne _health;        // разбитый самолёт финишировать не может

    private bool[] _passed;
    private bool _running;

    public int Passed { get; private set; }
    public int Total => _gates.Length;
    public bool Landed { get; private set; }
    public float Elapsed { get; private set; }

    private void Awake()
    {
        _passed = new bool[_gates.Length];
        for (int i = 0; i < _gates.Length; i++) _gates[i].Bind(this, i);
        _landingZone.isTrigger = true;
        RefreshColors();
    }

    private void FixedUpdate()
    {
        if (Landed || _health.Destroyed) return;

        float speed = _vehicle.linearVelocity.magnitude;
        if (!_running && speed > _startSpeed) _running = true;
        if (_running) Elapsed += Time.fixedDeltaTime;

        // Посадка: самолёт уже летал, стоит в зоне финиша и почти остановился
        if (_running && _landingZone.bounds.Contains(_vehicle.position) && speed < _stopSpeed)
        {
            Landed = true;
            _score.Add(5, "посадка");
        }
    }

    public void OnGateEntered(int index, Rigidbody body)
    {
        // Наш самолёт, рамка ещё не пройдена, летим в её сторону (у самолёта несколько коллайдеров —
        // триггер срабатывает для каждого, но второй раз рамка уже отмечена)
        if (body != _vehicle || Landed || _passed[index]) return;
        if (Vector3.Dot(body.linearVelocity, _gates[index].transform.forward) <= 0f) return;

        _passed[index] = true;
        Passed++;
        _score.Add(1, $"рамка {index + 1}");
        RefreshColors();
    }

    private void RefreshColors()
    {
        int next = System.Array.IndexOf(_passed, false);
        for (int i = 0; i < _gates.Length; i++)
            _gates[i].SetColor(_passed[i] ? PassedColor : i == next ? NextColor : PendingColor);
    }
}
