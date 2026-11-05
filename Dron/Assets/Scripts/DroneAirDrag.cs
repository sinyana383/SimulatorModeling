using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Квадратичное сопротивление воздуха и ветер для дрона — та же формула, что у ядра в проекте Cannon (QuadraticDrag):
// F = -1/2 * rho * Cd * A * |v_отн| * v_отн,  v_отн = v - ветер (скорость дрона относительно воздуха).
// Ветер действует только через сопротивление: без сопротивления воздух дрон «не чувствует», как и в реальности.
// G — сопротивление вкл/выкл, V — ветер вкл/выкл (то же самое — галочками на панели «Воздух»).
// К ветру с панели добавляется ветер зон трассы (WindArea), пока дрон внутри зоны
[RequireComponent(typeof(Rigidbody))]
public class DroneAirDrag : MonoBehaviour
{
    [Header("Сопротивление воздуха")]
    [SerializeField] private bool drag = true;
    [SerializeField, Min(0f)] private float airDensity = 1.225f;     // кг/м^3, воздух у земли
    [SerializeField, Min(0f)] private float dragCoefficient = 1f;    // плоский корпус-коробка (у сферы 0.47)
    // Площади граней корпуса в его осях, м^2: по X и Z — бок 0.6 × 0.15, по Y — верх 0.6 × 0.6 (как BoxCollider)
    [SerializeField] private Vector3 faceArea = new Vector3(0.09f, 0.36f, 0.09f);

    [Header("Ветер")]
    [SerializeField] private bool wind = false;
    [SerializeField] private Vector3 windVelocity = new Vector3(4f, 0f, 0f);  // м/с, по умолчанию боковой (поперёк коридора)

    private Rigidbody body;
    // Зоны ветра (WindArea), в которых дрон сейчас находится; зоны могут перекрываться — ветры складываются
    private readonly List<WindArea> areas = new List<WindArea>();

    // Сеттеры — для панели «Воздух» (WindPanel): галочки и ползунки меняют те же поля, что и G / V
    public bool DragEnabled { get => drag; set => drag = value; }
    public bool WindEnabled { get => wind; set => wind = value; }
    public Vector3 WindVelocity { get => windVelocity; set => windVelocity = value; }
    public Vector3 GlobalWind => wind ? windVelocity : Vector3.zero;   // ветер с панели (V)
    public Vector3 AreaWind { get; private set; }                       // сумма ветров зон, где сейчас дрон
    public Vector3 CurrentWind { get; private set; }                    // полный ветер = GlobalWind + AreaWind
    public Vector3 DragForce { get; private set; }

    public void EnterArea(WindArea area)
    {
        if (!areas.Contains(area)) areas.Add(area);
    }

    public void ExitArea(WindArea area)
    {
        areas.Remove(area);
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        // Встроенное сопротивление Unity линейное (не по формуле) — выключаем, чтобы считать только своё
        body.linearDamping = 0f;
    }

    // Нажатия читаем в Update, как T у стабилизатора: в FixedUpdate короткое нажатие можно пропустить
    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.gKey.wasPressedThisFrame) drag = !drag;
        if (keyboard.vKey.wasPressedThisFrame) wind = !wind;
    }

    private void FixedUpdate()
    {
        // Зоны ветра — часть трассы, они дуют всегда; V включает/выключает только общий ветер с панели
        Vector3 areaWind = Vector3.zero;
        foreach (WindArea area in areas) areaWind += area.WindVelocity;
        AreaWind = areaWind;
        CurrentWind = GlobalWind + areaWind;
        DragForce = drag ? ComputeDrag(body.linearVelocity - CurrentWind) : Vector3.zero;

        // Сила в центре масс — момента нет, наклон по-прежнему задают только пилот и стабилизатор
        if (drag) body.AddForce(DragForce, ForceMode.Force);
    }

    private Vector3 ComputeDrag(Vector3 relativeVelocity)
    {
        float speed = relativeVelocity.magnitude;
        if (speed < 1e-6f) return Vector3.zero;

        // Площадь, которую корпус-коробка подставляет потоку: проекция коробки на плоскость ⟂ потоку
        // равна сумме площадей граней, умноженных на |cos| угла между нормалью грани и потоком.
        // Направление берём в осях корпуса: наклонённый дрон подставляет потоку часть «крыши»
        Vector3 local = transform.InverseTransformDirection(relativeVelocity / speed);
        float area = faceArea.x * Mathf.Abs(local.x)
                     + faceArea.y * Mathf.Abs(local.y)
                     + faceArea.z * Mathf.Abs(local.z);

        return -0.5f * airDensity * dragCoefficient * area * speed * relativeVelocity;
    }
}
