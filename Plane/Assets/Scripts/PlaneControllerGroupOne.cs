using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Читает Action Map «Plane» и раздаёт сигналы модулям: Pitch → руль высоты, Roll → элероны (разница крыльев),
// Yaw → руль направления (киль), Throttle → двигатель.
// Управление аэродинамическое: отклоняем руль (меняем угол атаки поверхности), а не прикладываем момент
public class PlaneControllerGroupOne : MonoBehaviour
{
    [Header("Ввод")]
    [SerializeField] private InputActionReference _pitch;
    [SerializeField] private InputActionReference _roll;
    [SerializeField] private InputActionReference _yaw;
    [SerializeField] private InputActionReference _throttle;

    [Header("Корпус")]
    [SerializeField] private Rigidbody _body;
    [FormerlySerializedAs("_centerOfmass")] [SerializeField] private Vector3 _centerOfMass = Vector3.zero;
    [Tooltip("Моменты инерции (тангаж X, рысканье Y, крен Z), кг·м².")]
    [SerializeField] private Vector3 _inertiaTensor = new(2000f, 2500f, 1500f);

    [Header("Модули")]
    [SerializeField] private AeroSurfaceGroupOne _leftWing;
    [SerializeField] private AeroSurfaceGroupOne _rightWing;
    [SerializeField] private AeroSurfaceGroupOne _elevator;
    [SerializeField] private AeroSurfaceGroupOne _rudder;
    [SerializeField] private PlaneEngineGroupOne _engine;
    [SerializeField, Min(0f)] private float _throttleRate = 0.5f;    // доля газа в секунду: Shift 2 с — 100%

    [Header("Отладка")]
    [Tooltip("Начальная скорость вдоль носа, м/с. 0 — старт с полосы; 45 — проверка планирования в воздухе (занятие 7).")]
    [SerializeField, Min(0f)] private float _startSpeed;
    [SerializeField, Range(0f, 1f)] private float _startThrottle;

    private float _throttleLevel;

    public float ThrottleLevel => _throttleLevel;

    private void Awake()
    {
        if (_body == null)
            _body = GetComponent<Rigidbody>();

        // Unity считает центр масс и тензор по коллайдерам (куб фюзеляжа и шарики колёс) — получилось бы
        // совсем не то, что в схеме. Задаём явно; в инспекторе Rigidbody этих значений нет
        _body.centerOfMass = _centerOfMass;
        _body.inertiaTensor = _inertiaTensor;
        _body.inertiaTensorRotation = Quaternion.identity;

        _body.linearVelocity = transform.forward * _startSpeed;
        _throttleLevel = _startThrottle;
    }

    // Действия из ассета сами не включаются: без Enable() ReadValue всегда даёт 0
    private void OnEnable()
    {
        _pitch.action.Enable();
        _roll.action.Enable();
        _yaw.action.Enable();
        _throttle.action.Enable();
    }

    private void OnDisable()
    {
        _pitch.action.Disable();
        _roll.action.Disable();
        _yaw.action.Disable();
        _throttle.action.Disable();
    }

    private void FixedUpdate()
    {
        // ReadValue — состояние «сейчас», а не событие кадра, поэтому его можно читать в FixedUpdate
        float pitch = _pitch.action.ReadValue<float>(); // +1 — штурвал на себя, нос вверх
        float roll = _roll.action.ReadValue<float>();   // +1 — крен вправо
        float yaw = _yaw.action.ReadValue<float>();     // +1 — нос вправо

        // Правило знаков: положительное отклонение увеличивает подъёмную силу поверхности
        _elevator.Deflection = -pitch;  // подъёмная сила хвоста вниз → хвост опускается → нос вверх
        _leftWing.Deflection = roll;    // левое крыло поднимается, правое опускается → крен вправо
        _rightWing.Deflection = -roll;
        _rudder.Deflection = yaw;       // сила на киле влево → хвост влево → нос вправо

        // Throttle из Input System — скорость движения рычага, а не уровень газа: уровень накапливаем,
        // иначе самолёт летел бы только пока зажата клавиша
        _throttleLevel = Mathf.Clamp01(_throttleLevel + _throttle.action.ReadValue<float>() * _throttleRate * Time.fixedDeltaTime);
        _engine.Throttle = _throttleLevel;
    }
}
