using UnityEngine;

// Аэродинамическая поверхность: крыло, стабилизатор или киль.
// Сила считается по скорости САМОЙ ТОЧКИ поверхности (с учётом вращения корпуса) и прикладывается в этой точке.
// Оси поверхности: forward — хорда, right — размах, up — нормаль профиля
public class AeroSurfaceGroupOne : MonoBehaviour
{
    [SerializeField] private Rigidbody _body;
    [Tooltip("Необязательно: без ветра — штиль.")]
    [SerializeField] private PlaneWindGroupOne _wind;

    [Header("Геометрия")]
    [SerializeField, Min(0f)] private float _area = 8f;              // S, м²

    [Header("Профиль")]
    [SerializeField] private float _liftSlope = 5f;                  // dCL/dα, 1/рад
    [SerializeField] private float _zeroLiftAoa = -3f;               // °, угол атаки, при котором CL = 0
    [SerializeField] private float _stallAngle = 15f;                // ° от угла нулевой подъёмной силы

    [Header("Сопротивление")]
    [SerializeField, Min(0f)] private float _cd0 = 0.03f;            // сопротивление формы и трения
    [SerializeField, Min(0f)] private float _inducedFactor = 0.06f;  // k в CD = CD0 + k·CL² (индуктивное)

    [Header("Руль")]
    [Tooltip("На сколько градусов меняется угол атаки при отклонении руля на 1.")]
    [SerializeField] private float _controlAuthority;

    private float _deflection;

    // Отклонение руля −1..1. Положительное — больше подъёмной силы у этой поверхности
    public float Deflection
    {
        get => _deflection;
        set => _deflection = Mathf.Clamp(value, -1f, 1f);
    }

    // 0 — поток обтекает плавно, 1 — глубокий срыв (читает HUD для индикатора «СВАЛИВАНИЕ»)
    public float StallDepth { get; private set; }

    // Последние посчитанные силы, Н (для отладки и HUD)
    public float Lift { get; private set; }
    public float Drag { get; private set; }

    private void Awake()
    {
        if (_body == null)
            _body = GetComponentInParent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        Vector3 position = transform.position;
        // Скорость точки, а не центра масс: при вращении хвост движется иначе, чем центр,
        // и сам создаёт восстанавливающую силу — отсюда устойчивость и демпфирование.
        // Аэродинамике важна скорость относительно воздуха: вычитаем ветер
        Vector3 velocity = _body.GetPointVelocity(position);
        // Ветер в ЭТОЙ точке: общий + зоны турбулентности (у левого и правого крыла он чуть разный)
        if (_wind != null) velocity -= _wind.WindAt(position);
        float speed = velocity.magnitude;
        // Без скорости направление потока не определено
        if (speed < 0.5f)
        {
            StallDepth = 0f;
            Lift = Drag = 0f;
            return;
        }

        Vector3 flowDir = velocity / speed;
        // Подъёмная сила перпендикулярна и потоку, и размаху (а не просто transform.up)
        Vector3 liftAxis = Vector3.Cross(flowDir, transform.right);
        if (liftAxis.sqrMagnitude < 1e-6f) return;
        liftAxis.Normalize();

        float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(velocity));
        // Руль не прикладывает момент, а «поворачивает» профиль в расчёте: меняет эффективный угол атаки.
        // В инспекторе углы в градусах, в формулах — радианы
        float alpha = aoa + _deflection * _controlAuthority * Mathf.Deg2Rad - _zeroLiftAoa * Mathf.Deg2Rad;

        float cl = AeroMath.LiftCoefficient(alpha, _liftSlope, _stallAngle * Mathf.Deg2Rad, out float stallDepth);
        float cd = AeroMath.DragCoefficient(_cd0, _inducedFactor, cl, alpha, stallDepth);
        StallDepth = stallDepth;

        float qS = AeroMath.DynamicPressure(speed) * _area;
        // Галочка «Сопротивление» на панели «Воздух» (G) выключает D — подъёмная сила остаётся
        bool drag = _wind == null || _wind.DragEnabled;
        Lift = qS * cl;
        Drag = drag ? qS * cd : 0f;
        // Подъёмная — поперёк потока, сопротивление — против движения точки
        Vector3 force = liftAxis * Lift - flowDir * Drag;
        _body.AddForceAtPosition(force, position, ForceMode.Force);
    }
}
