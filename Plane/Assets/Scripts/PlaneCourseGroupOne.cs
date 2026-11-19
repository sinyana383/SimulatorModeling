using UnityEngine;

// Маршрут: старт с полосы → рамки по порядку → посадка в зоне финиша (вторая полоса).
// Время идёт с момента, когда самолёт тронулся с места старта, и останавливается, когда он
// после всех рамок остановился в зоне посадки. Сесть, не пройдя все рамки, — финиш не засчитывается
// Счёт: каждая рамка по порядку +1, пролёт мимо следующей рамки — промах (точность, как у пушки), посадка — бонус
public class PlaneCourseGroupOne : MonoBehaviour
{
    private static readonly Color PendingColor = new Color(0.9f, 0.9f, 0.9f);
    private static readonly Color NextColor = new Color(1f, 0.8f, 0.1f);
    private static readonly Color PassedColor = new Color(0.2f, 0.8f, 0.3f);

    [SerializeField] private Rigidbody _vehicle;
    [SerializeField] private PlaneGateGroupOne[] _gates;
    [Tooltip("Триггер-коробка над полосой посадки.")]
    [SerializeField] private BoxCollider _landingZone;
    [SerializeField, Min(0f)] private float _startSpeed = 1f;    // м/с: быстрее — значит, тронулись, время пошло
    [SerializeField, Min(0f)] private float _stopSpeed = 2f;     // м/с: медленнее в зоне посадки — сели

    [Header("Счёт (как в пушке)")]
    [Tooltip("Необязательно: без него маршрут работает как раньше.")]
    [SerializeField] private PlaneScoreGroupOne _score;
    [Tooltip("Необязательно: разбитый самолёт финишировать не может.")]
    [SerializeField] private PlaneHealthGroupOne _health;
    [SerializeField, Min(1f)] private float _missRadius = 120f; // м: пролетели плоскость рамки ближе — промах

    private bool _running;
    private PlaneFrameCrossingGroupOne _crossing;

    public int Passed { get; private set; }
    public int Total => _gates.Length;
    public bool AllGatesPassed => Passed >= _gates.Length;
    public bool Landed { get; private set; }
    public float Elapsed { get; private set; }

    // Самолёт сейчас в зоне посадки (по центру масс, без учёта высоты коробки — её задаёт сама коробка)
    public bool InLandingZone => _landingZone != null && _landingZone.bounds.Contains(_vehicle.position);

    private void Awake()
    {
        for (int i = 0; i < _gates.Length; i++) _gates[i].Bind(this, i);
        if (_landingZone != null) _landingZone.isTrigger = true;
        RefreshColors();
    }

    private void FixedUpdate()
    {
        if (Landed || (_health != null && _health.Destroyed)) return;

        float speed = _vehicle.linearVelocity.magnitude;
        if (!_running && speed > _startSpeed) _running = true;
        if (_running) Elapsed += Time.fixedDeltaTime;

        // Промах: пролетели плоскость СЛЕДУЮЩЕЙ рамки рядом с ней, но не через проём
        if (_score != null && !AllGatesPassed &&
            _crossing.Crossed(_gates[Passed].transform, _vehicle.position, _missRadius))
            _score.RegisterMiss($"рамка {Passed + 1}");

        // Посадка: все рамки пройдены, самолёт в зоне и почти остановился (на земле, в воздухе так медленно не летают)
        if (AllGatesPassed && InLandingZone && speed < _stopSpeed)
        {
            Landed = true;
            _running = false;
            if (_score != null) _score.RegisterLanding();
        }
    }

    public void OnGateEntered(PlaneGateGroupOne gate, Rigidbody body)
    {
        // Только наш самолёт, только следующая по порядку рамка и только в её направлении
        if (body != _vehicle || Landed || gate.Index != Passed) return;
        if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

        Passed++;
        _crossing.Reset();
        if (_score != null) _score.RegisterHit(1, $"рамка {Passed} / {_gates.Length}", false);
        RefreshColors();
    }

    private void RefreshColors()
    {
        for (int i = 0; i < _gates.Length; i++)
            _gates[i].SetColor(i < Passed ? PassedColor : i == Passed ? NextColor : PendingColor);
    }
}
