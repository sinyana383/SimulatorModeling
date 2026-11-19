using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Телеметрия самолёта на Canvas в сцене (слева сверху): скорость, высота, угол атаки, вертикальная скорость,
// газ и тяга, крен/тангаж/курс, перегрузка и индикатор срыва.
// Обычный UI Text, а не TextMeshPro: в проекте не импортированы TMP Essentials (как и в дроне).
// R перезапускает сцену — удобно повторять взлёт на приёме
[RequireComponent(typeof(Rigidbody))]
public class PlaneHudGroupOne : MonoBehaviour
{
    [SerializeField] private PlaneControllerGroupOne _controller;
    [SerializeField] private PlaneEngineGroupOne _engine;
    [Tooltip("Крылья, по которым показываем срыв (левое и правое).")]
    [SerializeField] private AeroSurfaceGroupOne[] _wings;
    [SerializeField] private Text _statusText;
    [Tooltip("Необязательно: без ветра воздушная скорость равна путевой.")]
    [SerializeField] private PlaneWindGroupOne _wind;
    [Tooltip("Необязательно: маршрут из рамок с посадкой.")]
    [SerializeField] private PlaneCourseGroupOne _course;

    [Header("Игра: счёт и прочность (необязательно)")]
    [SerializeField] private PlaneScoreGroupOne _score;
    [SerializeField] private PlaneHealthGroupOne _health;
    [SerializeField] private Text _scoreText;          // «СЧЁТ / Точность», как у пушки
    [SerializeField] private UnityEngine.UI.Image _healthFill;   // полоска прочности (Image Type = Filled)
    [SerializeField] private Text _healthText;
    [SerializeField] private Text _messageText;        // по центру: «+3 бонус», «САМОЛЁТ РАЗБИТ»
    [SerializeField, Min(0f)] private float _messageTime = 2f;

    private Rigidbody _body;
    private Vector3 _previousVelocity;
    private float _gForce = 1f;

    public float GForce => _gForce;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _previousVelocity = _body.linearVelocity;
    }

    private void FixedUpdate()
    {
        // Ускорение по разности скоростей за шаг физики (в Update шаг другой — было бы неверно)
        Vector3 acceleration = (_body.linearVelocity - _previousVelocity) / Time.fixedDeltaTime;
        _previousVelocity = _body.linearVelocity;
        // Перегрузка — то, что чувствует пилот: (a − g) на ось «вверх» самолёта, в долях g.
        // Стоим или летим ровно: a = 0 → 1 g
        _gForce = Vector3.Dot(acceleration - Physics.gravity, transform.up) / -Physics.gravity.y;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        UpdateGameUi();
        if (_statusText == null) return;
        _statusText.text = BuildStatus();
    }

    private string BuildStatus()
    {
        Vector3 v = _body.linearVelocity;
        // Воздушная скорость — относительно воздуха (её «чувствуют» крылья), путевая — относительно земли
        // Ветер в точке самолёта: общий + зона турбулентности, если мы в ней
        Vector3 windVelocity = _wind != null ? _wind.WindAt(transform.position) : Vector3.zero;
        Vector3 air = v - windVelocity;
        // Угол атаки корпуса — между хордой (forward) и потоком, а не тангаж; поток — воздушная скорость
        float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(air)) * Mathf.Rad2Deg;
        if (air.magnitude < 0.5f) aoa = 0f; // на месте поток не определён, Atan2(0, 0) дал бы мусор
        float pitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        float roll = Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;

        bool stalled = false;
        foreach (AeroSurfaceGroupOne wing in _wings)
            stalled |= wing.StallDepth > 0f;

        string stall = stalled ? "\n<color=#ff4444><b><size=40>СВАЛИВАНИЕ</size></b></color>" : "";

        return $"Скорость: {air.magnitude:0.0} м/с ({air.magnitude * 3.6f:0} км/ч)   путевая {v.magnitude:0.0} м/с\n" +
               $"Высота: {transform.position.y:0} м\n" +
               $"Угол атаки: {aoa:0.0}°\n" +
               $"Вертикальная: {v.y:0.0} м/с\n" +
               $"Газ: {_controller.ThrottleLevel * 100f:0} %   Тяга: {_engine.Thrust / 1000f:0.00} кН\n" +
               $"Крен: {roll:0}°   Тангаж: {pitch:0}°   Курс: {transform.eulerAngles.y:0}°\n" +
               $"Перегрузка: {_gForce:0.0} g" +
               (_wind != null ? $"   Ветер: {windVelocity.magnitude:0.0} м/с" : "") + ZoneStatus() + stall + CourseStatus();
    }

    // Зона турбулентности, в которой сейчас самолёт
    private string ZoneStatus()
    {
        PlaneTurbulenceZoneGroupOne zone = _wind != null ? _wind.ZoneAt(transform.position) : null;
        if (zone == null) return "";

        string color = zone.ZoneLevel switch
        {
            PlaneTurbulenceZoneGroupOne.Level.Light => "#9f9",
            PlaneTurbulenceZoneGroupOne.Level.Moderate => "#fd6",
            _ => "#f66",
        };
        return $"\n<color={color}>Зона: {zone.Title} — {zone.KindName}, {zone.LevelName}</color>";
    }

    // Счёт, прочность, сообщения по центру
    private void UpdateGameUi()
    {
        if (_score != null && _scoreText != null)
            // <b>, <size> — теги форматирования (как в GameHud пушки)
            _scoreText.text = $"<size=44><b>СЧЁТ: {_score.Score}</b></size>\n" +
                              $"Точность: {_score.Accuracy}%   (рамок {_score.Hits}, мимо {_score.Misses}, бонусов {_score.BonusFrames})";

        if (_health != null)
        {
            float h = _health.Health01;
            if (_healthFill != null)
            {
                _healthFill.fillAmount = h;
                // Зелёный → жёлтый → красный; после удара полоска мигает белым
                Color color = h > 0.5f ? Color.Lerp(Color.yellow, Color.green, (h - 0.5f) * 2f) : Color.Lerp(Color.red, Color.yellow, h * 2f);
                if (Time.time - _health.LastDamageTime < 0.3f) color = Color.white;
                _healthFill.color = color;
            }
            if (_healthText != null)
                _healthText.text = $"Прочность: {_health.Health:0} / {_health.MaxHealth:0}";
        }

        if (_messageText == null) return;
        if (_health != null && _health.Destroyed)
            _messageText.text = "<color=#f44><b>САМОЛЁТ РАЗБИТ</b></color>\n<size=32>R — начать заново</size>";
        else if (_score != null && Time.time - _score.LastMessageTime < _messageTime)
            _messageText.text = _score.LastMessage;
        else
            _messageText.text = "";
    }

    // Рамки, время и финиш маршрута
    private string CourseStatus()
    {
        if (_course == null) return "";

        string result = $"\n<b>Рамки: {_course.Passed} / {_course.Total}</b>   Время: {_course.Elapsed:0.0} с";
        if (_course.Landed)
            result += "\n<color=#4c4><b><size=40>ФИНИШ — посадка выполнена!</size></b></color>";
        else if (_course.AllGatesPassed)
            result += "\n<color=#6cf>Все рамки пройдены — садитесь на полосу «ФИНИШ» и остановитесь</color>";
        else if (_course.InLandingZone)
            result += "\n<color=#e44>Сначала пройдите все рамки</color>";
        return result;
    }
}
