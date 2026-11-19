using UnityEngine;

// Сопротивление фюзеляжа — ТА ЖЕ формула, что у ядра в проекте Cannon (QuadraticDrag):
//   F = −½ · ρ · Cd · A · |v_отн| · v_отн,   v_отн = v − w (скорость относительно воздуха).
// Крылья и оперение своё сопротивление считают сами (AeroSurface: CD0 + k·CL² + срыв), а корпус — «коробка»
// без подъёмной силы, поэтому для него берём квадратичное сопротивление, как у ядра и у дрона.
// Площадь A — проекция корпуса на плоскость, перпендикулярную потоку (как у дрона): сумма площадей граней,
// умноженных на |cos| угла между нормалью грани и потоком. Летит носом вперёд — работает лоб (≈1 м²),
// скользит боком или проваливается в срыве — работает бок/брюхо (≈5 м²).
// Галочка «Сопротивление» (G) на панели «Воздух» выключает и эту силу, и сопротивление поверхностей
[RequireComponent(typeof(Rigidbody))]
public class PlaneBodyDragGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneWindGroupOne _air;
    [SerializeField, Min(0f)] private float _airDensity = AeroMath.AirDensity;   // кг/м³
    [Tooltip("Cd корпуса: обтекаемый фюзеляж ≈ 0.25 (у сферы-ядра 0.47, у коробки-дрона 1).")]
    [SerializeField, Min(0f)] private float _dragCoefficient = 0.25f;
    [Tooltip("Площади граней корпуса в его осях, м²: X — бок 1.1×4.5, Y — верх 1.1×4.5, Z — лоб 1.1×1.1 (скруглён).")]
    [SerializeField] private Vector3 _faceArea = new Vector3(4.9f, 4.9f, 1.0f);

    private Rigidbody _body;

    public Vector3 DragForce { get; private set; }

    private void Awake() => _body = GetComponent<Rigidbody>();

    private void FixedUpdate()
    {
        if (_air != null && !_air.DragEnabled)
        {
            DragForce = Vector3.zero;
            return;
        }

        Vector3 centre = _body.worldCenterOfMass;
        Vector3 wind = _air != null ? _air.WindAt(centre) : Vector3.zero;
        Vector3 relative = _body.linearVelocity - wind;
        float speed = relative.magnitude;
        if (speed < 1e-6f)
        {
            DragForce = Vector3.zero;
            return;
        }

        Vector3 local = transform.InverseTransformDirection(relative / speed);
        float area = _faceArea.x * Mathf.Abs(local.x) + _faceArea.y * Mathf.Abs(local.y) + _faceArea.z * Mathf.Abs(local.z);

        DragForce = -0.5f * _airDensity * _dragCoefficient * area * speed * relative;
        // В центре масс — момента нет: поворачивают самолёт только поверхности на плечах
        _body.AddForce(DragForce, ForceMode.Force);
    }
}
