using UnityEngine;

// Пропеллерный двигатель: тяга вдоль носа (forward), плавный отклик на газ, тяга падает с ростом скорости.
// Висит на пустом объекте в носу самолёта — в его позиции и прикладывается сила
public class PlaneEngineGroupOne : MonoBehaviour
{
    [SerializeField] private Rigidbody _body;
    [Tooltip("Необязательно: винт «цепляет» воздух, поэтому тяга зависит от скорости относительно воздуха.")]
    [SerializeField] private PlaneWindGroupOne _wind;

    [Header("Тяга")]
    [SerializeField, Min(0f)] private float _maxThrust = 3500f;      // Н, тяга на месте при полном газе
    [SerializeField, Min(1f)] private float _zeroThrustSpeed = 80f;  // м/с, на этой скорости винт уже не тянет
    [SerializeField, Min(0f)] private float _response = 2f;          // 1/с: от 0 до 100% газа за 1/2 = 0,5 с

    [Header("Вид")]
    [Tooltip("Лопасть винта (только картинка, на физику не влияет).")]
    [SerializeField] private Transform _propeller;
    [SerializeField] private float _maxPropellerRpm = 1500f;         // об/мин при полном газе

    private float _smoothedThrottle;

    // Заданный газ 0..1 (выставляет PlaneController)
    public float Throttle { get; set; }

    // Текущая тяга, Н (читает HUD)
    public float Thrust { get; private set; }

    private void Awake()
    {
        if (_body == null)
            _body = GetComponentInParent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        // Газ — желаемое значение, а сама тяга догоняет его с ограниченной скоростью: без этого тяга прыгает
        // мгновенно и самолёт дёргается
        _smoothedThrottle = Mathf.MoveTowards(_smoothedThrottle, Mathf.Clamp01(Throttle), _response * Time.fixedDeltaTime);

        // Скорость вдоль носа не меньше нуля: при откате назад тяга не должна «вырастать» больше максимальной
        // Скорость берём относительно воздуха (встречный ветер уменьшает тягу так же, как собственная скорость)
        Vector3 airVelocity = _body.linearVelocity - (_wind != null ? _wind.WindAt(transform.position) : Vector3.zero);
        float forwardSpeed = Mathf.Max(0f, Vector3.Dot(airVelocity, transform.forward));
        // T = Tmax · газ · (1 − v / v0): чем быстрее летим, тем хуже винт «цепляет» воздух
        Thrust = _maxThrust * _smoothedThrottle * Mathf.Clamp01(1f - forwardSpeed / _zeroThrustSpeed);

        _body.AddForceAtPosition(transform.forward * Thrust, transform.position, ForceMode.Force);
    }

    private void Update()
    {
        if (_propeller == null) return;

        // Вращение винта — только визуал, поэтому в Update; ось вращения — нос самолёта
        float degreesPerSecond = _maxPropellerRpm * 6f * _smoothedThrottle; // 1 об/мин = 6 °/с
        _propeller.Rotate(transform.forward, degreesPerSecond * Time.deltaTime, Space.World);
    }
}
