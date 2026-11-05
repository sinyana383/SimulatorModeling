using UnityEngine;

// Маршрут: старт с полосы → рамки по порядку → посадка в зоне финиша (вторая полоса).
// Время идёт с момента, когда самолёт тронулся с места старта, и останавливается, когда он
// после всех рамок остановился в зоне посадки. Сесть, не пройдя все рамки, — финиш не засчитывается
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

    private bool _running;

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
        if (Landed) return;

        float speed = _vehicle.linearVelocity.magnitude;
        if (!_running && speed > _startSpeed) _running = true;
        if (_running) Elapsed += Time.fixedDeltaTime;

        // Посадка: все рамки пройдены, самолёт в зоне и почти остановился (на земле, в воздухе так медленно не летают)
        if (AllGatesPassed && InLandingZone && speed < _stopSpeed)
        {
            Landed = true;
            _running = false;
        }
    }

    public void OnGateEntered(PlaneGateGroupOne gate, Rigidbody body)
    {
        // Только наш самолёт, только следующая по порядку рамка и только в её направлении
        if (body != _vehicle || Landed || gate.Index != Passed) return;
        if (Vector3.Dot(body.linearVelocity, gate.transform.forward) <= 0f) return;

        Passed++;
        RefreshColors();
    }

    private void RefreshColors()
    {
        for (int i = 0; i < _gates.Length; i++)
            _gates[i].SetColor(i < Passed ? PassedColor : i == Passed ? NextColor : PendingColor);
    }
}
