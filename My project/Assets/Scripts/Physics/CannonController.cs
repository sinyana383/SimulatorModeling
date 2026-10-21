using UnityEngine;
using UnityEngine.InputSystem;

public class CannonController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;
    [SerializeField] private GameObject _projectilePregub;
    // Что двигаем по WASD/QE. CannonRoot лежит внутри модели пушки, поэтому по умолчанию берём
    // самый верхний объект иерархии — тогда едет вся пушка, а дуло и линия вместе с ней
    [SerializeField] private Transform _body;

    [SerializeField] private float _launchSpeed = 35f;

    [Header("Управление")]
    [SerializeField] private float _moveSpeed = 5f;      // м/с
    [SerializeField] private float _rotationSpeed = 60f; // градусов в секунду

    [Header("Границы острова")]
    // Коллайдер острова. Пушка ездит, только пока он есть под ней. Проверяем именно ЭТОТ коллайдер
    // (Collider.Raycast), а не любой: снизу ещё есть большая плоскость тумана с коллайдером — по ней ездить нельзя
    [SerializeField] private Collider _ground;
    [SerializeField] private float _edgeMargin = 0.3f; // насколько отступать от края (примерно полразмера пушки)

    [Header("Наклон ствола (R/F или стрелки вверх/вниз)")]
    // Модель ствола — только для вида; направление выстрела задаёт Muzzle
    [SerializeField] private Transform _barrel;
    [SerializeField] private float _pitchSpeed = 30f; // градусов в секунду
    [SerializeField] private float _minPitch = 5f;    // угол над горизонтом, градусы
    [SerializeField] private float _maxPitch = 80f;
    [SerializeField] private float _pitch;            // текущий угол (берётся из поворота Muzzle при старте)

    private Quaternion _barrelStartRotation;
    private float _startPitch;
    private float _heightAboveGround; // на сколько пушка выше поверхности острова (запоминаем на старте)

    [Header("Диапазоны снаряда")]
    [SerializeField] private float _minMass = 2f;      // кг
    [SerializeField] private float _maxMass = 6f;
    [SerializeField] private float _minRadius = 0.1f;  // м
    [SerializeField] private float _maxRadius = 0.2f;

    // Масса и радиус СЛЕДУЮЩЕГО выстрела — состояние пушки. Кубик бросаем один раз (в Start и после
    // выстрела), а потом одни и те же значения идут и в линию, и в ядро. SerializeField — чтобы
    // видеть их в инспекторе (менять руками не нужно, они перезапишутся после выстрела)
    [Header("Следующий снаряд")]
    [SerializeField] private float _nextMass;
    [SerializeField] private float _nextRadius;

    private int _shotsCount;

    public int ShotsCount => _shotsCount;
    // Для интерфейса (GameHud)
    public float NextMass => _nextMass;
    public float NextRadius => _nextRadius;
    public float Pitch => _pitch;

    private void Awake()
    {
        if (_trajectoryRenderer == null)
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();

        if (_body == null)
            _body = transform.root;

        // Угол над горизонтом = -X дула: в Unity поворот по X с минусом поднимает forward вверх.
        // DeltaAngle переводит 317° в -43°, поэтому получаем 43°
        if (_muzzle != null)
            _pitch = -Mathf.DeltaAngle(0f, _muzzle.localEulerAngles.x);
        _startPitch = _pitch;

        if (_barrel != null)
            _barrelStartRotation = _barrel.localRotation;
    }

    private void Start()
    {
        RollNextProjectile();

        // Пушка будет ехать по рельефу острова, сохраняя ту же высоту над поверхностью, что и сейчас
        if (_ground != null && TryGetGroundHeight(_body.position, out float groundY))
            _heightAboveGround = _body.position.y - groundY;
    }

    private void Update()
    {
        HandleMovementInput();
        HandlePitchInput();
        HandleFireInput();
        // Перерисовываем после движения, чтобы линия в этом же кадре стояла у нового положения дула
        UpdateTrajectory();
    }

    private void RollNextProjectile()
    {
        _nextMass = Random.Range(_minMass, _maxMass);
        _nextRadius = Random.Range(_minRadius, _maxRadius);
    }

    private void HandleMovementInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        // isPressed (а не wasPressedThisFrame) — движение длится, пока клавиша зажата
        Vector3 move = Vector3.zero;
        if (keyboard.wKey.isPressed) move.z += 1f;
        if (keyboard.sKey.isPressed) move.z -= 1f;
        if (keyboard.dKey.isPressed) move.x += 1f;
        if (keyboard.aKey.isPressed) move.x -= 1f;

        float turn = 0f;
        if (keyboard.eKey.isPressed) turn += 1f;
        if (keyboard.qKey.isPressed) turn -= 1f;

        // Движение по осям X и Z мира, умножаем на deltaTime, чтобы скорость не зависела от fps
        Vector3 delta = move * (_moveSpeed * Time.deltaTime);
        if (delta != Vector3.zero)
        {
            // Если по диагонали нельзя (упёрлись в край) — пробуем по одной оси: пушка «скользит» вдоль края,
            // а не застревает
            if (!TryMove(delta))
            {
                if (!TryMove(new Vector3(delta.x, 0f, 0f)))
                    TryMove(new Vector3(0f, 0f, delta.z));
            }
        }

        _body.Rotate(Vector3.up, turn * _rotationSpeed * Time.deltaTime, Space.World);
    }

    private bool TryMove(Vector3 delta)
    {
        if (delta == Vector3.zero) return false;

        Vector3 newPosition = _body.position + delta;

        // Коллайдер острова не задан — границ нет
        if (_ground == null)
        {
            _body.position = newPosition;
            return true;
        }

        if (!IsInsideIsland(newPosition, out float groundY))
            return false;

        newPosition.y = groundY + _heightAboveGround; // едем по рельефу
        _body.position = newPosition;
        return true;
    }

    // Остров под центром пушки и под четырьмя точками вокруг него на расстоянии _edgeMargin.
    // Так пушка не свешивается за край, даже если её центр ещё над островом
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

    // Луч сверху вниз только по коллайдеру острова. Попали — под точкой остров, hit.point.y — его высота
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

        _pitch = Mathf.Clamp(_pitch + pitchInput * _pitchSpeed * Time.deltaTime, _minPitch, _maxPitch);
        ApplyPitch();
    }

    private void ApplyPitch()
    {
        // Поворачиваем дуло вокруг его локальной оси X. Поворот вокруг Y делает _body (Q/E),
        // а дуло — его потомок, поэтому оба поворота складываются сами
        _muzzle.localRotation = Quaternion.Euler(-_pitch, 0f, 0f);

        // Модель ствола поворачиваем на столько же, на сколько угол изменился с начала игры.
        // Ось — «вправо» родителя ствола (у нас это сама пушка), чтобы наклон шёл вверх-вниз при любом повороте Q/E
        if (_barrel != null)
            _barrel.localRotation = Quaternion.AngleAxis(_startPitch - _pitch, Vector3.right) * _barrelStartRotation;
    }

    private void HandleFireInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Выстрел — разовое событие, поэтому здесь wasPressedThisFrame
        if (keyboard.spaceKey.wasPressedThisFrame)
            Fire();
    }

    private void Fire()
    {
        if (_projectilePregub == null || _muzzle == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;

        // Перерисовываем превью для текущего положения дула (пушка могла сдвинуться в этом кадре)
        // и оставляем его копию — с ней будет сравниваться красный след ядра
        _trajectoryRenderer.Draw(_muzzle.position, initialVelocity, _nextMass, _nextRadius);
        _trajectoryRenderer.LeavePreviewCopy();

        GameObject core = Instantiate(_projectilePregub, _muzzle.position, Quaternion.identity);

        // Те же _nextMass и _nextRadius, по которым сейчас нарисована линия.
        // Параметры воздуха общие и берутся у рендерера
        QuadraticDrag drag = core.GetComponent<QuadraticDrag>();
        drag.SetPhysicalParams(_nextMass, _nextRadius, _trajectoryRenderer.DragCoefficient,
            _trajectoryRenderer.AirDensity, _trajectoryRenderer.Wind, initialVelocity);

        _shotsCount++;
        Debug.Log($"Выстрел #{_shotsCount}: m = {_nextMass:F2} кг, r = {_nextRadius:F3} м");

        // Новая пара для следующего ядра; линия перестроится под неё в UpdateTrajectory этого же кадра
        RollNextProjectile();
    }

    private void UpdateTrajectory()
    {
        if (_muzzle == null || _trajectoryRenderer == null) return;

        Vector3 initialVelocity = _muzzle.forward * _launchSpeed;
        _trajectoryRenderer.Draw(_muzzle.position, initialVelocity, _nextMass, _nextRadius);
    }
}
