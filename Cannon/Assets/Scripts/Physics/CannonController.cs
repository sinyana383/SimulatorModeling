using UnityEngine;
using UnityEngine.InputSystem;

public class CannonController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;
    [SerializeField] private GameObject _corePrefab;

    // самый верхний объект иерархии
    [SerializeField] private Transform _root;


    [Header("Скорость")]
    [SerializeField] private float _launchSpeed = 35f;      // м/с
    [SerializeField] private float _moveSpeed = 5f;         // м/с
    [SerializeField] private float _rotationSpeed = 60f;    // градусов в секунду

    [Header("Границы острова")]
    [SerializeField] private Collider _ground;
    [SerializeField] private float _edgeMargin = 0.3f; // насколько отступать от края (примерно полразмера пушки)

    [Header("Вертикальный наклон")]
    [SerializeField] private Transform _barrel;
    [SerializeField] private float _pitchSpeed = 30f;
    [SerializeField] private float _minPitch = 5f;
    [SerializeField] private float _maxPitch = 80f;
    [SerializeField] private float _curPitch;

    private Quaternion _barrelStartRotation;
    private float _startPitch;
    private float _heightAboveGround;

    [Header("Параметры ядра")]
    [SerializeField] private float _minMass = 2f;      // кг
    [SerializeField] private float _maxMass = 6f;
    [SerializeField] private float _minRadius = 0.1f;  // м
    [SerializeField] private float _maxRadius = 0.2f;
    // true — каждый раз случайные m и r из диапазонов выше (как в задании),
    // false — игрок задаёт их сам (ползунки в интерфейсе), и после выстрела они не меняются
    [SerializeField] private bool _randomProjectile = true;
    [SerializeField] private float _manualMass = 3f;
    [SerializeField] private float _manualRadius = 0.15f;

    [Header("Следующий снаряд")]
    [SerializeField] private float _nextMass;
    [SerializeField] private float _nextRadius;

    private int _shotsCount;
    private float _predictedRange; // по горизонтали от дула до конца линии превью

    public int ShotsCount => _shotsCount;
    // Для интерфейса (GameHud)
    public float NextMass => _nextMass;
    public float NextRadius => _nextRadius;
    public float CurPitch => _curPitch;
    public bool IsRandomProjectile => _randomProjectile;
    public float PredictedRange => _predictedRange;

    private void Awake()
    {
        if (_trajectoryRenderer == null)
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();

        if (_root == null)
            _root = transform.root; // самый верхний объект иерархии
        
        // DeltaAngle a value between -179 and 180, in degrees
        if (_muzzle != null)
            _curPitch = -Mathf.DeltaAngle(0f, _muzzle.localEulerAngles.x);
        _startPitch = _curPitch;

        if (_barrel != null)
            _barrelStartRotation = _barrel.localRotation;
    }

    private void Start()
    {
        ChooseNextProjectile();

        // пушка сохраняет стартовую высоту
        if (_ground != null && TryGetGroundHeight(_root.position, out float groundY))
            _heightAboveGround = _root.position.y - groundY;
    }

    private void Update()
    {
        HandleMovementInput();
        HandlePitchInput();
        HandleFireInput();
        // Перерисовываем после движения, чтобы линия в этом же кадре стояла у нового положения дула
        UpdateTrajectory();
    }

    // Пара (m, r) для следующего ядра: случайная или заданная игроком
    private void ChooseNextProjectile()
    {
        if (_randomProjectile)
            RandomNextProjectile();
        else
        {
            _nextMass = _manualMass;
            _nextRadius = _manualRadius;
        }
    }

    private void RandomNextProjectile()
    {
        _nextMass = Random.Range(_minMass, _maxMass);
        _nextRadius = Random.Range(_minRadius, _maxRadius);
    }

    // Вызывается из интерфейса (галочка «Случайные m и r»)
    public void SetRandomProjectile(bool random)
    {
        _randomProjectile = random;
        ChooseNextProjectile(); // линия перестроится в UpdateTrajectory этого же кадра
    }

    // Вызываются из интерфейса (ползунки). В случайном режиме значения запоминаются, но не применяются
    public void SetManualMass(float mass)
    {
        _manualMass = Mathf.Max(0.001f, mass);
        if (!_randomProjectile) _nextMass = _manualMass;
    }

    public void SetManualRadius(float radius)
    {
        _manualRadius = Mathf.Max(0.001f, radius);
        if (!_randomProjectile) _nextRadius = _manualRadius;
    }

    private void HandleMovementInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        // длится, пока клавиша зажата
        Vector3 move = Vector3.zero;
        if (keyboard.wKey.isPressed) move.z += 1f;
        if (keyboard.sKey.isPressed) move.z -= 1f;
        if (keyboard.dKey.isPressed) move.x += 1f;
        if (keyboard.aKey.isPressed) move.x -= 1f;

        float turn = 0f;
        if (keyboard.eKey.isPressed) turn += 1f;
        if (keyboard.qKey.isPressed) turn -= 1f;

        // Движение по осям X и Z
        Vector3 delta = move * (_moveSpeed * Time.deltaTime);
        if (delta != Vector3.zero)
        {
            // скользит вдоль края, если уперлась
            if (!TryMove(delta))
            {
                if (!TryMove(new Vector3(delta.x, 0f, 0f)))
                    TryMove(new Vector3(0f, 0f, delta.z));
            }
        }

        _root.Rotate(Vector3.up, turn * _rotationSpeed * Time.deltaTime, Space.World);
    }

    private bool TryMove(Vector3 delta)
    {
        if (delta == Vector3.zero) return false;

        Vector3 newPosition = _root.position + delta;

        // границ нет
        if (_ground == null)
        {
            _root.position = newPosition;
            return true;
        }

        if (!IsInsideIsland(newPosition, out float groundY))
            return false;

        newPosition.y = groundY + _heightAboveGround; // едем по рельефу
        _root.position = newPosition;
        return true;
    }

    // Остров под центром пушки и под четырьмя точками вокруг него на расстоянии _edgeMargin
    private bool IsInsideIsland(Vector3 center, out float groundY)
    {
        if (!TryGetGroundHeight(center, out groundY))
            return false;

        Vector3[] offsets =
        {
            Vector3.forward * _edgeMargin, Vector3.back * _edgeMargin,
            Vector3.left * _edgeMargin, Vector3.right * _edgeMargin
        };

        foreach (Vector3 offset in offsets)
        {
            if (!TryGetGroundHeight(center + offset, out _))
                return false;
        }

        return true;
    }

    // hit.point.y — высота острова
    private bool TryGetGroundHeight(Vector3 point, out float groundY)
    {
        Ray ray = new Ray(new Vector3(point.x, point.y + 20f, point.z), Vector3.down);
        if (_ground.Raycast(ray, out RaycastHit hit, 100f))
        {
            groundY = hit.point.y;
            return true;
        }

        groundY = 0f;
        return false;
    }

    private void HandlePitchInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        float pitchInput = 0f;
        if (keyboard.rKey.isPressed || keyboard.upArrowKey.isPressed) pitchInput += 1f;
        if (keyboard.fKey.isPressed || keyboard.downArrowKey.isPressed) pitchInput -= 1f;
        if (pitchInput == 0f) return;

        _curPitch = Mathf.Clamp(_curPitch + pitchInput * _pitchSpeed * Time.deltaTime, _minPitch, _maxPitch);
        ApplyPitch();
    }

    private void ApplyPitch()
    {
        _muzzle.localRotation = Quaternion.Euler(-_curPitch, 0f, 0f);

        // Модель ствола поворачиваем на столько же
        if (_barrel != null)
            _barrel.localRotation = Quaternion.AngleAxis(_startPitch - _curPitch, Vector3.right) * _barrelStartRotation;
    }

    private void HandleFireInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        
        if (keyboard.spaceKey.wasPressedThisFrame)
            Fire();
    }

    private void Fire()
    {
        if (_corePrefab == null || _muzzle == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;
        
        _trajectoryRenderer.Draw(_muzzle.position, initialVelocity, _nextMass, _nextRadius);
        _trajectoryRenderer.LeavePreviewCopy();

        GameObject core = Instantiate(_corePrefab, _muzzle.position, Quaternion.identity);
        
        // Параметры воздуха общие и берутся у _trajectoryRenderer
        QuadraticDrag drag = core.GetComponent<QuadraticDrag>();
        drag.SetPhysicalParams(_nextMass, _nextRadius, _trajectoryRenderer.DragCoefficient,
            _trajectoryRenderer.AirDensity, _trajectoryRenderer.Wind, initialVelocity);

        _shotsCount++;
        // Debug.Log($"Выстрел #{_shotsCount}: m = {_nextMass:F2} кг, r = {_nextRadius:F3} м");
        
        ChooseNextProjectile();
    }

    private void UpdateTrajectory()
    {
        if (_muzzle == null || _trajectoryRenderer == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;
        Vector3 end = _trajectoryRenderer.Draw(_muzzle.position, initialVelocity, _nextMass, _nextRadius);

        // Дальность — расстояние по земле (без высоты) от дула до конца линии. Показывается в интерфейсе
        Vector3 flat = end - _muzzle.position;
        flat.y = 0f;
        _predictedRange = flat.magnitude;
    }
}
