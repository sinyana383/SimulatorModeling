using UnityEngine;
using UnityEngine.InputSystem;

// Квадратичное сопротивление воздуха и ветер для дрона — та же формула, что у ядра в проекте Cannon (QuadraticDrag):
// F = -1/2 * rho * Cd * A * |v_отн| * v_отн,  v_отн = v - ветер (скорость дрона относительно воздуха).
// Ветер действует только через сопротивление: без сопротивления воздух дрон «не чувствует», как и в реальности.
// G — сопротивление вкл/выкл, V — ветер вкл/выкл (то же самое — галочками на панели «Воздух»)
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
    [SerializeField] private Vector3 windVelocity = new Vector3(4f, 0f, 0f);  // м/с, постоянная часть, боковой (поперёк коридора)
    // Порывы: к постоянному ветру добавляется плавный шум Перлина до ±gustStrength по каждой оси
    [SerializeField, Min(0f)] private float gustStrength = 0f;              // м/с, 0 — без порывов
    [SerializeField, Min(0.01f)] private float gustFrequency = 0.3f;        // Гц, как часто меняются порывы

    private Rigidbody body;

    // Сеттеры — для панели «Воздух» (WindPanel): галочки и ползунки меняют те же поля, что и G / V
    public bool DragEnabled { get => drag; set => drag = value; }
    public bool WindEnabled { get => wind; set => wind = value; }
    public Vector3 WindVelocity { get => windVelocity; set => windVelocity = value; }
    public float GustStrength { get => gustStrength; set => gustStrength = Mathf.Max(0f, value); }
    public Vector3 CurrentWind { get; private set; }
    public Vector3 DragForce { get; private set; }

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
        CurrentWind = wind ? WindAt(Time.fixedTime) : Vector3.zero;
        DragForce = drag ? ComputeDrag(body.linearVelocity - CurrentWind) : Vector3.zero;

        // Сила в центре масс — момента нет, наклон по-прежнему задают только пилот и стабилизатор
        if (drag) body.AddForce(DragForce, ForceMode.Force);
    }

    private Vector3 WindAt(float time)
    {
        if (gustStrength <= 0f) return windVelocity;

        // PerlinNoise даёт 0..1, переводим в -1..1; разные сдвиги по y — независимые порывы по осям
        float t = time * gustFrequency;
        Vector3 gust = new Vector3(
            Mathf.PerlinNoise(t, 0.1f) * 2f - 1f,
            (Mathf.PerlinNoise(t, 3.7f) * 2f - 1f) * 0.3f,   // вертикальные порывы слабее
            Mathf.PerlinNoise(t, 7.3f) * 2f - 1f);
        return windVelocity + gust * gustStrength;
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
