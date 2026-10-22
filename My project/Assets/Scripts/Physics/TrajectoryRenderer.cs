using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Отрисовка")]
    [SerializeField] private int _pointsCount = 400; // 400 * 0.02(default Time.fixedDeltaTime) = 8 сек полета
    [SerializeField] private float _widthLine = 0.2f;
    [SerializeField] private Color _lineColor = new Color(0.15f, 0.35f, 1f); // синий — виден на светлом тумане
    [SerializeField] private float _previewCopyLifetime = 10f; // сколько живёт копия превью, оставленная выстрелом

    [Header("Физика воздуха")]
    [SerializeField] private float _dragCoefficient = 0.47f; // сфера, аэродин. сопротив
    [SerializeField] private float _airDensity = 1.225f;     // кг/м^3, плотность воздуха на уровне моря
    [SerializeField] private Vector3 _wind = Vector3.zero;   // м/с

    private LineRenderer _line;
    private Vector3[] _points;

    // параметры воздуха отсюда передаёт ядру, у линии и ядра они одинаковые
    public float DragCoefficient => _dragCoefficient;
    public float AirDensity => _airDensity;
    // Ветер можно менять из интерфейса (GameHud). Ядро получает ветер в момент выстрела, поэтому
    // новое значение действует на линию сразу, а на ядра — начиная со следующего выстрела
    public Vector3 Wind
    {
        get => _wind;
        set => _wind = value;
    }

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();

        _line.useWorldSpace = true;
        _line.startWidth = _widthLine;
        _line.endWidth = _widthLine;
        // Прозрачный шейдер без записи глубины тогда красный след ядра,
        // который лежит ровно на этой линии, рисуется поверх неё целиком, а не «пунктиром»
        _line.material = new Material(Shader.Find("Sprites/Default"));
        // Плоскости тумана (FogDown/FogUp) тоже прозрачные и в той же очереди 3000 — Unity мог рисовать туман
        // ПОСЛЕ линии и закрашивать её, поэтому линия была видна кусками. Очередь 3100 = всегда после тумана
        _line.material.renderQueue = 3100;
        _line.startColor = _lineColor;
        _line.endColor = _lineColor;

        if (_pointsCount < 2) _pointsCount = 2;
        _points = new Vector3[_pointsCount];
    }

    // Рисует траекторию до первого столкновения и возвращает последнюю точку
    public Vector3 Draw(Vector3 startPos, Vector3 startVelocity, float mass, float radius)
    {
        // Шаг такой же, как у Rigidbody (FixedUpdate)
        float dt = Time.fixedDeltaTime;
        float area = Mathf.PI * radius * radius;
        Vector3 position = startPos;
        Vector3 velocity = startVelocity;
        int count = 0;

        while (count < _pointsCount)
        {
            _points[count++] = position;

            // Fd = -1/2 * rho * Cd * A * |v| * v  (v — скорость относительно ветра)
            Vector3 vRel = velocity - _wind;
            float speed = vRel.magnitude;
            Vector3 drag = speed > 1e-6f
                ? (-0.5f * _airDensity * _dragCoefficient * area * speed) * vRel
                : Vector3.zero;

            // delta vel = a * delta time; a = F / m
            velocity += (Physics.gravity + drag / mass) * dt;
            Vector3 step = velocity * dt;

            // Проверка не наткнулось ли ядро на коллайдер
            if (Physics.SphereCast(position, radius, step.normalized, out RaycastHit hit, step.magnitude,
                    ~0, QueryTriggerInteraction.Ignore))
            {
                if (count == _pointsCount) count--; // массив заполнен — освобождаем место под точку касания
                // Центр ядра в момент касания
                _points[count++] = position + step.normalized * hit.distance;
                break;
            }

            position += step;
        }

        _line.positionCount = count;
        _line.SetPositions(_points); // берёт только первые positionCount точек
        return _points[count - 1];
    }

    // оставляет копию линии после запуска ядра
    public void LeavePreviewCopy()
    {
        GameObject copyObject = new GameObject("PreviewCopy");
        LineRenderer copy = copyObject.AddComponent<LineRenderer>();
        copy.useWorldSpace = true;
        copy.startWidth = _widthLine;
        copy.endWidth = _widthLine;
        copy.sharedMaterial = _line.sharedMaterial;
        // Чуть прозрачнее основной линии
        Color copyColor = _lineColor;
        copyColor.a = 0.6f;
        copy.startColor = copyColor;
        copy.endColor = copyColor;

        copy.positionCount = _line.positionCount;
        copy.SetPositions(_points); // в _points лежат точки последнего Draw

        Destroy(copyObject, _previewCopyLifetime);
    }
}
